using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;

namespace GameChat.Cli;

/// <summary>Experimental transport for a player-installed GitHub Copilot CLI.</summary>
public sealed class CopilotSession : IChatSession
{
    readonly string executable;
    readonly bool optedIn;
    readonly ICliProcessLauncher? processLauncher;
    readonly ConcurrentDictionary<string, CancellationTokenSource> active = new();
    static readonly string[] arguments = ["--silent", "--stream", "off", "--model", "auto", "--available-tools=gamechat_no_tools", "--deny-tool=shell", "--deny-tool=read", "--deny-tool=write", "--deny-tool=memory", "--disable-builtin-mcps", "--no-custom-instructions", "--no-auto-update", "--no-ask-user", "--disallow-temp-dir", "--disable-client-telemetry", "--sync-session=off", "--log-level", "none"];

    public CopilotSession(string executable, bool experimentalOptIn = false, ICliProcessLauncher? processLauncher = null)
    {
        if (!Path.IsPathFullyQualified(executable)) throw new ArgumentException("Select an absolute CLI executable path.", nameof(executable));
        this.executable = executable;
        this.processLauncher = processLauncher;
        optedIn = experimentalOptIn;
    }

    public async Task<CliCapability> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var (versionText, _, versionExit) = await CodexReadinessCheck.InspectAsync(executable, ["--version"], cancellationToken, processLauncher);
            var match = Regex.Match(versionText, @"^GitHub Copilot CLI (\d+\.\d+\.\d+)\b");
            if (versionExit != 0 || !match.Success || !Version.TryParse(match.Groups[1].Value, out var version)) return new(false, "", "unavailable");
            var (help, _, helpExit) = await CodexReadinessCheck.InspectAsync(executable, ["--help"], cancellationToken, processLauncher);
            string[] required = ["--silent", "--stream", "--model", "--available-tools", "--deny-tool", "--disable-builtin-mcps", "--no-custom-instructions", "--no-auto-update", "--no-ask-user", "--disallow-temp-dir", "--disable-client-telemetry", "--sync-session", "--log-level"];
            var supported = version >= new Version(1, 0, 107) && helpExit == 0 && required.All(flag => Regex.IsMatch(help, Regex.Escape(flag) + @"(?![\w-])"));
            return new(true, match.Groups[1].Value, supported ? "experimental_unverified" : "unsupported_cli");
        }
        catch { return new(false, "", "unavailable"); }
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
        string? directory = null;
        try
        {
            source.Token.ThrowIfCancellationRequested();
            var capability = await CheckAsync(source.Token);
            source.Token.ThrowIfCancellationRequested();
            if (capability.Status != "experimental_unverified") { onEvent(new(requestId, "error", "Copilot CLI unavailable or missing required controls.")); return; }
            directory = Path.Combine(Path.GetTempPath(), "gamechat-copilot-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            await File.WriteAllTextAsync(Path.Combine(directory, "providers.json"), "{\"providers\":[],\"models\":[]}", source.Token);
            process = CliProcess.Start(executable, arguments, directory, new Dictionary<string, string> { ["COPILOT_PROVIDERS_CONFIG"] = Path.Combine(directory, "providers.json") }, processLauncher);
            using var kill = source.Token.Register(() => CliProcess.Kill(process));
            var stderr = CliProcess.DrainAsync(process.StandardError, source.Token);
            async Task WriteInput()
            {
                try
                {
                    await process.StandardInput.WriteAsync(CliProcess.BuildPrompt(payload!).AsMemory(), source.Token);
                    process.StandardInput.Close();
                }
                catch { CliProcess.Kill(process); throw; }
            }
            async Task<string> ReadOutput()
            {
                try
                {
                    var output = new StringBuilder(); var buffer = new char[4096]; int count;
                    while ((count = await process.StandardOutput.ReadAsync(buffer, source.Token)) != 0)
                    {
                        output.Append(buffer, 0, count);
                        if (Encoding.UTF8.GetByteCount(output.ToString()) > 65536) throw new InvalidOperationException();
                    }
                    return output.ToString().Trim();
                }
                catch { CliProcess.Kill(process); throw; }
            }
            var write = WriteInput(); var read = ReadOutput();
            await Task.WhenAll(write, read, stderr, process.WaitForExitAsync(source.Token));
            var text = await read;
            if (process.ExitCode != 0 || text.Length == 0) throw new InvalidOperationException();
            source.Token.ThrowIfCancellationRequested(); onEvent(new(requestId, "completed", text));
        }
        catch (OperationCanceledException) { onEvent(deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested ? new(requestId, "error", "CLI request timed out.") : new(requestId, "cancelled")); }
        catch { onEvent(new(requestId, "error", "CLI request failed.")); }
        finally { if (process != null) { CliProcess.Kill(process); process.Dispose(); } active.TryRemove(requestId, out _); if (directory != null) { try { Directory.Delete(directory, true); } catch { } } }
    }
}
