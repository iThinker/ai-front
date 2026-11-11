using System.Collections.Concurrent;
using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GameChat.Cli;

/// <summary>Experimental player-installed Antigravity CLI transport; authentication and isolation are unverified.</summary>
public sealed class AntigravitySession : IChatSession
{
    readonly string executable;
    readonly bool optedIn;
    readonly ICliProcessLauncher? processLauncher;
    readonly ConcurrentDictionary<string, CancellationTokenSource> active = new();
    const string Settings = "{\"toolPermission\":\"strict\",\"permissions\":{\"deny\":[\"read_file(*)\",\"write_file(*)\",\"read_url(*)\",\"execute_url(*)\",\"command(*)\",\"mcp(*)\"]},\"historySize\":0,\"modelProvider\":\"\"}";
    static readonly string[] arguments = ["--input-format", "stream-json", "--output-format", "stream-json", "--disable-slash-commands", "--settings", Settings];

    public AntigravitySession(string executable, bool experimentalOptIn = false, ICliProcessLauncher? processLauncher = null)
    {
        if (!Path.IsPathFullyQualified(executable)) throw new ArgumentException("Select an absolute CLI executable path.", nameof(executable));
        this.executable = executable;
        this.processLauncher = processLauncher; optedIn = experimentalOptIn;
    }

    /// <summary>Checks CLI version and required flags; this does not check authentication.</summary>
    public async Task<CliCapability> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var (output, _, versionExit) = await CodexReadinessCheck.InspectAsync(executable, ["--version"], cancellationToken, processLauncher);
            var version = output.Trim();
            if (versionExit != 0 || !Regex.IsMatch(version, @"^\d+\.\d+\.\d+$") || !Version.TryParse(version, out var parsed)) return new(false, "", "invalid_cli_version");
            var (help, helpError, helpExit) = await CodexReadinessCheck.InspectAsync(executable, ["--help"], cancellationToken, processLauncher);
            if (helpExit != 0) return new(true, version, "cli_help_failed");
            help += "\n" + helpError;
            string[] required = ["--input-format", "--output-format", "--disable-slash-commands", "--settings"];
            var supported = parsed >= new Version(1, 5, 3) && required.All(flag => Regex.IsMatch(help, Regex.Escape(flag) + @"(?![\w-])"));
            return new(true, version, supported ? "experimental_unverified" : "unsupported_cli");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return new(false, "", "cli_timed_out"); }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 2) { return new(false, "", "cli_not_found"); }
        catch { return new(false, "", "cli_start_failed"); }
    }

    public void Cancel(string requestId) { if (active.TryGetValue(requestId, out var source)) { try { source.Cancel(); } catch (ObjectDisposedException) { } } }

    public async Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request)); if (onEvent is null) throw new ArgumentNullException(nameof(onEvent));
        if (!optedIn) { onEvent(new(requestId, "error", "Experimental CLI transport is not enabled.")); return; }
        var (payload, error) = CliProcess.BuildPayload(requestId, request);
        if (error != null) { onEvent(new(requestId, "error", error)); return; }
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        if (!active.TryAdd(requestId, source)) { onEvent(new(requestId, "error", "Request already active.")); return; }
        ICliProcess? process = null;
        string? workingDirectory = null;
        try
        {
            source.Token.ThrowIfCancellationRequested();
            var capability = await CheckAsync(source.Token);
            source.Token.ThrowIfCancellationRequested();
            if (capability.Status != "experimental_unverified") { onEvent(new(requestId, "error", "Antigravity CLI installation check failed.")); return; }
            workingDirectory = Path.Combine(Path.GetTempPath(), "gamechat-antigravity-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workingDirectory);
            process = CliProcess.Start(executable, arguments, workingDirectory, processLauncher: processLauncher);
            using var kill = source.Token.Register(() => CliProcess.Kill(process));
            var stderr = CliProcess.DrainAsync(process.StandardError, source.Token);
            var input = JsonSerializer.Serialize(new { @event = "user", message = new { content = CliProcess.BuildPrompt(payload!) } });
            async Task WriteInput()
            {
                try { await process.StandardInput.WriteLineAsync(input.AsMemory(), source.Token); process.StandardInput.Close(); }
                catch { CliProcess.Kill(process); throw; }
            }
            async Task<string> ReadOutput()
            {
                try
                {
                    var state = 0; var fragments = new StringBuilder(); var finalText = ""; var events = 0;
                    while (await CliProcess.ReadLineBoundedAsync(process.StandardOutput, 131072, source.Token) is { } line)
                    {
                        if (++events > 10000) throw new InvalidOperationException();
                        using var json = JsonDocument.Parse(line); var root = json.RootElement; var type = CliProcess.Get(root, "event");
                        if (type == "init" && state == 0 && root.TryGetProperty("init", out var init) && CliProcess.Get(init, "permission_mode") == "strict") { state = 1; continue; }
                        if (type == "step_update" && state == 1 && root.TryGetProperty("step_update", out var step))
                        {
                            var kind = CliProcess.Get(step, "step_type");
                            if (kind == "tool" || step.TryGetProperty("tool_info", out _) || step.TryGetProperty("subagent_info", out _)) throw new InvalidOperationException();
                            if (kind is not ("user_input" or "agent_response" or "checkpoint")) throw new InvalidOperationException();
                            if (kind == "agent_response") { fragments.Append(CliProcess.Get(step, "text_delta")); if (Encoding.UTF8.GetByteCount(fragments.ToString()) > 65536) throw new InvalidOperationException(); }
                            continue;
                        }
                        if (type == "result" && state == 1 && root.TryGetProperty("result", out var result) && CliProcess.Get(result, "status") == "SUCCESS")
                        {
                            finalText = CliProcess.Get(result, "response");
                            if (string.IsNullOrEmpty(finalText) || Encoding.UTF8.GetByteCount(finalText) > 65536 || (fragments.Length > 0 && fragments.ToString() != finalText)) throw new InvalidOperationException();
                            state = 2; continue;
                        }
                        throw new InvalidOperationException();
                    }
                    if (state != 2) throw new InvalidOperationException();
                    return finalText;
                }
                catch { CliProcess.Kill(process); throw; }
            }
            var read = ReadOutput(); var write = WriteInput();
            await Task.WhenAll(read, write);
            await process.WaitForExitAsync(source.Token); await stderr;
            if (process.ExitCode != 0) throw new InvalidOperationException();
            source.Token.ThrowIfCancellationRequested(); onEvent(new(requestId, "completed", await read));
        }
        catch (OperationCanceledException) { onEvent(deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested ? new(requestId, "error", "CLI request timed out.") : new(requestId, "cancelled")); }
        catch { onEvent(new(requestId, "error", "CLI request failed.")); }
        finally { if (process != null) { CliProcess.Kill(process); process.Dispose(); } active.TryRemove(requestId, out _); if (workingDirectory != null) { try { Directory.Delete(workingDirectory, true); } catch { } } }
    }
}
