using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace GameChat.Cli;

/// <summary>Reports whether the selected Codex CLI recognizes a ChatGPT login.</summary>
public sealed record CodexReadiness(CliCapability Capability, bool? LoggedIn, string AuthMode);

/// <summary>Checks local Codex capability and login mode without sending a prompt.</summary>
public static class CodexReadinessCheck
{
    internal static async Task<(string Output, string Error, int Exit)> InspectAsync(string executable, string[] args, CancellationToken cancellationToken, ICliProcessLauncher? processLauncher = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        timeout.Token.ThrowIfCancellationRequested();
        using var process = CliProcess.Start(executable, args, processLauncher: processLauncher);
        using var kill = timeout.Token.Register(() => CliProcess.Kill(process));
        process.StandardInput.Close();
        async Task<string> Read(StreamReader reader)
        {
            var output = new StringBuilder(); var buffer = new char[4096]; int count;
            while ((count = await reader.ReadAsync(buffer, timeout.Token)) != 0)
            {
                if (output.Length + count > 262144) throw new InvalidOperationException();
                output.Append(buffer, 0, count);
            }
            return output.ToString();
        }
        try
        {
            var stdout = Read(process.StandardOutput); var stderr = Read(process.StandardError);
            await process.WaitForExitAsync(timeout.Token);
            return (await stdout, await stderr, process.ExitCode);
        }
        finally { CliProcess.Kill(process); }
    }

    public static async Task<CodexReadiness> CheckAsync(string executable, CancellationToken cancellationToken = default, ICliProcessLauncher? processLauncher = null)
    {
        var capability = await new CodexSession(executable, processLauncher: processLauncher).CheckAsync(cancellationToken);
        if (capability.Status != "experimental_unverified") return new(capability, null, "unknown");
        try
        {
            var (output, error, exit) = await InspectAsync(executable, ["login", "status"], cancellationToken, processLauncher);
            var text = (output + "\n" + error).Trim();
            if (exit == 0 && text == "Logged in using ChatGPT") return new(capability, true, "chatgpt");
            if (exit == 0 && text == "Logged in using an API key") return new(capability, true, "api_key");
            if (exit != 0 && text == "Not logged in") return new(capability, false, "none");
        }
        catch { }
        return new(capability, null, "unknown");
    }
}

/// <summary>Experimental player-installed Codex CLI transport. The player must authenticate separately.</summary>
public sealed class CodexSession : IChatSession
{
    readonly string executable;
    readonly bool optedIn;
    readonly ICliProcessLauncher? processLauncher;
    readonly ConcurrentDictionary<string, CancellationTokenSource> active = new();
    static readonly string[] arguments = ["-a", "never", "exec", "--json", "--ephemeral", "--ignore-user-config", "--skip-git-repo-check", "--sandbox", "read-only", "-c", "forced_login_method=\"chatgpt\"", "-c", "web_search=\"disabled\"", "--disable", "multi_agent", "--disable", "shell_tool", "--disable", "hooks", "--disable", "plugins", "--disable", "apps", "--disable", "view_image", "--disable", "browser_use", "--disable", "computer_use", "-"];

    public CodexSession(string executable, bool experimentalOptIn = false, ICliProcessLauncher? processLauncher = null)
    {
        if (!Path.IsPathFullyQualified(executable)) throw new ArgumentException("Select an absolute CLI executable path.", nameof(executable));
        this.executable = executable;
        this.processLauncher = processLauncher; optedIn = experimentalOptIn;
    }

    public async Task<CliCapability> CheckAsync(CancellationToken cancellationToken = default)
    {
        var version = await CodexCompatibility.CheckAsync(executable, cancellationToken, processLauncher);
        if (!version.Installed) return version;
        try
        {
            var (help, _, exit) = await CodexReadinessCheck.InspectAsync(executable, ["exec", "--help"], cancellationToken, processLauncher);
            string[] required = ["--json", "--ephemeral", "--ignore-user-config", "--skip-git-repo-check", "--sandbox", "--disable"];
            return new(true, version.Version, exit == 0 && required.All(flag => System.Text.RegularExpressions.Regex.IsMatch(help, System.Text.RegularExpressions.Regex.Escape(flag) + @"(?![\w-])")) ? "experimental_unverified" : "unsupported_cli");
        }
        catch { return new(false, "", "unavailable"); }
    }

    public void Cancel(string requestId) { if (active.TryGetValue(requestId, out var source)) { try { source.Cancel(); } catch (ObjectDisposedException) { } } }

    public async Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request)); if (onEvent is null) throw new ArgumentNullException(nameof(onEvent));
        if (!optedIn) { onEvent(new(requestId, "error", "Experimental CLI transport is not enabled.")); return; }
        var (payload, validationError) = CliProcess.BuildPayload(requestId, request);
        if (validationError != null) { onEvent(new(requestId, "error", validationError)); return; }
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        if (!active.TryAdd(requestId, source)) { onEvent(new(requestId, "error", "Request already active.")); return; }
        ICliProcess? process = null;
        string? workingDirectory = null;
        try
        {
            source.Token.ThrowIfCancellationRequested();
            var readiness = await CodexReadinessCheck.CheckAsync(executable, source.Token, processLauncher);
            source.Token.ThrowIfCancellationRequested();
            if (readiness.Capability.Status != "experimental_unverified" || readiness.AuthMode != "chatgpt") { onEvent(new(requestId, "error", "Codex CLI or ChatGPT login unavailable.")); return; }
            workingDirectory = Path.Combine(Path.GetTempPath(), "gamechat-codex-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workingDirectory);
            process = CliProcess.Start(executable, arguments, workingDirectory, processLauncher: processLauncher);
            using var kill = source.Token.Register(() => CliProcess.Kill(process));
            var stderr = CliProcess.DrainAsync(process.StandardError, source.Token);
            await process.StandardInput.WriteAsync(CliProcess.BuildPrompt(payload!).AsMemory(), source.Token); process.StandardInput.Close();
            var text = ""; var state = 0; int events = 0;
            while (await CliProcess.ReadLineBoundedAsync(process.StandardOutput, 131072, source.Token) is { } line)
            {
                if (++events > 10000) throw new InvalidOperationException();
                using var json = JsonDocument.Parse(line); var root = json.RootElement; var type = CliProcess.Get(root, "type");
                if (type == "thread.started" && state == 0) { state = 1; continue; }
                if (type == "turn.started" && state == 1) { state = 2; continue; }
                if (type == "turn.completed" && state == 2) { state = 3; continue; }
                if (state != 2 || type is not ("item.started" or "item.updated" or "item.completed")) throw new InvalidOperationException();
                if (!root.TryGetProperty("item", out var item)) throw new InvalidOperationException();
                var kind = CliProcess.Get(item, "type");
                if (kind == "agent_message" && type == "item.completed")
                {
                    text = CliProcess.Get(item, "text");
                    if (Encoding.UTF8.GetByteCount(text) > 65536) throw new InvalidOperationException();
                }
                else if (kind != "agent_message" && kind != "reasoning") throw new InvalidOperationException();
            }
            await process.WaitForExitAsync(source.Token); await stderr;
            if (state != 3 || process.ExitCode != 0 || string.IsNullOrEmpty(text)) throw new InvalidOperationException();
            source.Token.ThrowIfCancellationRequested(); onEvent(new(requestId, "completed", text));
        }
        catch (OperationCanceledException) { onEvent(deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested ? new(requestId, "error", "CLI request timed out.") : new(requestId, "cancelled")); }
        catch { onEvent(new(requestId, "error", "CLI request failed.")); }
        finally { if (process != null) { CliProcess.Kill(process); process.Dispose(); } active.TryRemove(requestId, out _); if (workingDirectory != null) { try { Directory.Delete(workingDirectory, true); } catch { } } }
    }
}
