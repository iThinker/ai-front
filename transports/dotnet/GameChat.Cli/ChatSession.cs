using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace GameChat.Cli;

public sealed record ChatTurn(string User, string Assistant);
public sealed record ChatRequest(string Message, long ContextRevision, string? ContextJson = null, string? Guidance = null, IReadOnlyList<ChatTurn>? History = null);
public sealed record ChatEvent(string RequestId, string Kind, string Text = "");

public interface IChatSession
{
    Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default);
    void Cancel(string requestId);
}

public sealed class OfflineFixture : IChatSession
{
    public Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
    {
        onEvent(new(requestId, cancellationToken.IsCancellationRequested ? "cancelled" : "completed", cancellationToken.IsCancellationRequested ? "" : "Offline fixture response."));
        return Task.CompletedTask;
    }
    public void Cancel(string requestId) { }
}

public sealed record CliCapability(bool Installed, string Version, string Status);

public sealed class ClaudeCodeSession : IChatSession
{
    readonly string executable;
    readonly bool optedIn;
    readonly ConcurrentDictionary<string, CancellationTokenSource> active = new();
    static readonly string[] arguments = ["-p", "--output-format", "stream-json", "--verbose", "--include-partial-messages", "--restricted", "--safe-mode", "--tools", "", "--disallowedTools", "mcp__*", "--strict-mcp-config", "--mcp-config", "{\"mcpServers\":{}}", "--permission-prompts", "none", "--no-chrome", "--no-session-persistence"];

    public ClaudeCodeSession(string executable, bool experimentalOptIn = false)
    {
        if (!Path.IsPathFullyQualified(executable)) throw new ArgumentException("Select an absolute CLI executable path.", nameof(executable));
        this.executable = executable;
        optedIn = experimentalOptIn;
    }

    public async Task<CliCapability> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var versionOutput = await InspectAsync("--version", 1024, cancellationToken);
            var version = System.Text.RegularExpressions.Regex.Match(versionOutput, @"^\d+\.\d+\.\d+").Value;
            if (!Version.TryParse(version, out var parsed)) return new(false, "", "unavailable");
            var help = await InspectAsync("--help", 262144, cancellationToken);
            string[] required = ["--restricted", "--safe-mode", "--tools", "--disallowedTools", "--strict-mcp-config", "--mcp-config", "--permission-prompts", "--no-chrome", "--no-session-persistence", "--include-partial-messages"];
            var supported = parsed >= new Version(2, 1, 259) && required.All(flag => System.Text.RegularExpressions.Regex.IsMatch(help, System.Text.RegularExpressions.Regex.Escape(flag) + @"(?![\w-])"));
            return new(true, version, supported ? "experimental_unverified" : "unsupported_cli");
        }
        catch { return new(false, "", "unavailable"); }
    }

    async Task<string> InspectAsync(string argument, int limit, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        using var process = Start(executable, new[] { argument });
        using var kill = timeout.Token.Register(() => Kill(process));
        var stderr = DrainAsync(process.StandardError, timeout.Token);
        try
        {
            var output = new StringBuilder();
            var buffer = new char[4096];
            int count;
            while ((count = await process.StandardOutput.ReadAsync(buffer, timeout.Token)) != 0)
            {
                if (output.Length + count > limit) throw new InvalidOperationException();
                output.Append(buffer, 0, count);
            }
            await process.WaitForExitAsync(timeout.Token);
            await stderr;
            if (process.ExitCode != 0) throw new InvalidOperationException();
            return output.ToString();
        }
        finally { Kill(process); }
    }

    public void Cancel(string requestId) { if (active.TryGetValue(requestId, out var source)) { try { source.Cancel(); } catch (ObjectDisposedException) { } } }

    public async Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(onEvent);
        if (!optedIn) { onEvent(new(requestId, "error", "Experimental CLI transport is not enabled.")); return; }
        if (string.IsNullOrEmpty(requestId) || string.IsNullOrWhiteSpace(request.Message) || Encoding.UTF8.GetByteCount(request.Message) > 16384 || Encoding.UTF8.GetByteCount((request.ContextJson ?? "") + (request.Guidance ?? "")) > 16384)
        { onEvent(new(requestId, "error", "Invalid or oversized request.")); return; }
        try
        {
            if (request.ContextJson != null)
                ShowcaseController.Scope(new ContextSnapshot(request.ContextJson, request.Guidance ?? ""));
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException) { onEvent(new(requestId, "error", "Invalid context JSON.")); return; }
        var history = request.History?.ToArray() ?? Array.Empty<ChatTurn>();
        if (history.Length > 20 || history.Any(turn => turn == null || turn.User == null || turn.Assistant == null) ||
            history.Sum(turn => (long)Encoding.UTF8.GetByteCount(turn.User) + Encoding.UTF8.GetByteCount(turn.Assistant)) > 65536 || HistorySize(history) > 65536)
        { onEvent(new(requestId, "error", "Invalid or oversized history.")); return; }
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        source.CancelAfter(TimeSpan.FromSeconds(120));
        if (!active.TryAdd(requestId, source)) { onEvent(new(requestId, "error", "Request already active.")); return; }
        Process? process = null;
        var terminal = false;
        var emitted = 0;
        var finalText = "";
        try
        {
            source.Token.ThrowIfCancellationRequested();
            var capability = await CheckAsync(source.Token);
            source.Token.ThrowIfCancellationRequested();
            if (capability.Status != "experimental_unverified")
            {
                onEvent(new(requestId, "error", capability.Status == "unsupported_cli" ? "Installed CLI lacks required controls." : "CLI installation check failed."));
                return;
            }
            process = Start(executable, arguments);
            using var kill = source.Token.Register(() => Kill(process));
            var stderr = DrainAsync(process.StandardError, source.Token);
            var payload = JsonSerializer.Serialize(new { message = request.Message, context_revision = request.ContextRevision, context = request.ContextJson == null ? (JsonElement?)null : JsonSerializer.Deserialize<JsonElement>(request.ContextJson), guidance = request.Guidance, history = history.Length == 0 ? null : WireHistory(history) }, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });
            await process.StandardInput.WriteAsync(payload.AsMemory(), source.Token);
            process.StandardInput.Close();
            while (true)
            {
                var line = await ReadLineBoundedAsync(process.StandardOutput, 131072, source.Token);
                if (line == null) break;
                using var json = JsonDocument.Parse(line);
                var root = json.RootElement;
                var type = Get(root, "type");
                if (type == "stream_event" && root.TryGetProperty("event", out var ev))
                {
                    if (ev.TryGetProperty("content_block", out var block) && Get(block, "type") == "tool_use") throw new InvalidOperationException();
                    if (ev.TryGetProperty("delta", out var delta) && Get(delta, "type") == "text_delta")
                    {
                        var value = Get(delta, "text");
                        emitted += Encoding.UTF8.GetByteCount(value);
                        if (emitted > 65536) throw new InvalidOperationException();
                        source.Token.ThrowIfCancellationRequested();
                        onEvent(new(requestId, "delta", value));
                    }
                }
                if (type == "assistant" && root.TryGetProperty("message", out var message) && message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array && content.EnumerateArray().Any(x => Get(x, "type") == "tool_use")) throw new InvalidOperationException();
                if (type == "result")
                {
                    if (Get(root, "subtype") != "success" || (root.TryGetProperty("is_error", out var error) && error.ValueKind == JsonValueKind.True)) throw new InvalidOperationException();
                    finalText = emitted == 0 ? Get(root, "result") : "";
                    if (Encoding.UTF8.GetByteCount(finalText) > 65536) throw new InvalidOperationException();
                    terminal = true;
                }
            }
            await process.WaitForExitAsync(source.Token);
            await stderr;
            if (!terminal || process.ExitCode != 0) throw new InvalidOperationException();
            source.Token.ThrowIfCancellationRequested();
            onEvent(new(requestId, "completed", finalText));
        }
        catch (OperationCanceledException) { onEvent(new(requestId, cancellationToken.IsCancellationRequested || source.IsCancellationRequested ? "cancelled" : "error")); }
        catch { onEvent(new(requestId, "error", "CLI request failed.")); }
        finally { if (process != null) { Kill(process); process.Dispose(); } active.TryRemove(requestId, out _); }
    }

    static object[] WireHistory(IEnumerable<ChatTurn> history) => history.Select(turn => (object)new { user = turn.User, assistant = turn.Assistant }).ToArray();
    internal static int HistorySize(IEnumerable<ChatTurn> history) => JsonSerializer.SerializeToUtf8Bytes(WireHistory(history)).Length;

    internal static Process Start(string executable, IEnumerable<string> args)
    {
        var info = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Path.GetTempPath(), CreateNoWindow = true };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        var inherited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "PATH", "HOME", "USER", "LOGNAME", "TMPDIR", "TMP", "TEMP", "SYSTEMROOT", "WINDIR", "APPDATA", "LOCALAPPDATA", "USERPROFILE", "LANG", "LC_ALL" };
        foreach (var key in info.Environment.Keys.ToArray())
            if (!inherited.Contains(key)) info.Environment.Remove(key);
        return Process.Start(info) ?? throw new InvalidOperationException();
    }
    static string Get(JsonElement value, string name) => value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var child) && child.ValueKind == JsonValueKind.String ? child.GetString() ?? "" : "";
    internal static void Kill(Process process) { try { if (!process.HasExited) process.Kill(true); } catch { } }
    internal static async Task DrainAsync(StreamReader reader, CancellationToken token) { var buffer = new char[4096]; while (await reader.ReadAsync(buffer, token) != 0) { } }
    internal static async Task<string?> ReadLineBoundedAsync(StreamReader reader, int limit, CancellationToken token)
    {
        var b = new StringBuilder(); var one = new char[1];
        while (await reader.ReadAsync(one, token) != 0) { if (one[0] == '\n') return b.ToString(); if (b.Length >= limit) throw new InvalidOperationException(); b.Append(one[0]); }
        return b.Length == 0 ? null : b.ToString();
    }
}

/// <summary>Recognizes Codex without starting a session or inspecting account credentials.</summary>
public static class CodexCompatibility
{
    public static async Task<CliCapability> CheckAsync(string executable, CancellationToken cancellationToken = default)
    {
        if (!Path.IsPathFullyQualified(executable)) throw new ArgumentException("Select an absolute CLI executable path.", nameof(executable));
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            timeout.Token.ThrowIfCancellationRequested();
            using var process = ClaudeCodeSession.Start(executable, new[] { "--version" });
            using var kill = timeout.Token.Register(() => ClaudeCodeSession.Kill(process));
            try
            {
                process.StandardInput.Close();
                var stderr = ClaudeCodeSession.DrainAsync(process.StandardError, timeout.Token);
                var first = await ClaudeCodeSession.ReadLineBoundedAsync(process.StandardOutput, 1024, timeout.Token) ?? "";
                var stdout = ClaudeCodeSession.DrainAsync(process.StandardOutput, timeout.Token);
                await process.WaitForExitAsync(timeout.Token);
                await Task.WhenAll(stdout, stderr);
                var match = System.Text.RegularExpressions.Regex.Match(first, @"^codex-cli (\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?)\s*$");
                return process.ExitCode == 0 && match.Success
                    ? new(true, match.Groups[1].Value, "unverified_tool_isolation")
                    : new(false, "", "unavailable");
            }
            finally { ClaudeCodeSession.Kill(process); }
        }
        catch { return new(false, "", "unavailable"); }
    }
}
