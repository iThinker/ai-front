using System.Text;
using System.Text.Json;

namespace GameChat.Cli;

/// <summary>Reports limited local CLI readiness without sending a prompt or exposing account details.</summary>
public sealed record ClaudeReadiness(CliCapability Capability, bool? LoggedIn, string AuthMode);

/// <summary>Checks the selected CLI and its reported authentication state.</summary>
public static class ClaudeReadinessCheck
{
    public static async Task<ClaudeReadiness> CheckAsync(string executable, CancellationToken cancellationToken = default)
    {
        var capability = await new ClaudeCodeSession(executable).CheckAsync(cancellationToken);
        if (capability.Status != "experimental_unverified") return new(capability, null, "unknown");
        try
        {
            var (help, helpExit) = await InspectAsync(executable, new[] { "auth", "status", "--help" }, cancellationToken);
            if (helpExit != 0 || !help.Contains("--json", StringComparison.Ordinal)) return new(capability, null, "unknown");
            var (output, exit) = await InspectAsync(executable, new[] { "auth", "status", "--json" }, cancellationToken);
            if (exit is not (0 or 1)) return new(capability, null, "unknown");
            using var json = JsonDocument.Parse(output);
            var root = json.RootElement;
            bool? loggedIn = root.TryGetProperty("loggedIn", out var login) ? login.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => null
            } : null;
            var mode = root.TryGetProperty("authMethod", out var method) && method.ValueKind == JsonValueKind.String ? method.GetString() : null;
            mode = mode is "claude.ai" or "console" or "api_key" or "bedrock" or "vertex" or "foundry" or "none" ? mode : "unknown";
            return new(capability, loggedIn, mode);
        }
        catch { return new(capability, null, "unknown"); }
    }

    static async Task<(string Output, int ExitCode)> InspectAsync(string executable, string[] args, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        timeout.Token.ThrowIfCancellationRequested();
        using var process = ClaudeCodeSession.Start(executable, args);
        using var kill = timeout.Token.Register(() => ClaudeCodeSession.Kill(process));
        try
        {
            process.StandardInput.Close();
            var stderr = ClaudeCodeSession.DrainAsync(process.StandardError, timeout.Token);
            var output = new StringBuilder();
            var buffer = new char[4096];
            int count;
            while ((count = await process.StandardOutput.ReadAsync(buffer, timeout.Token)) != 0)
            {
                if (output.Length + count > 16384) throw new InvalidOperationException();
                output.Append(buffer, 0, count);
            }
            await process.WaitForExitAsync(timeout.Token);
            await stderr;
            return (output.ToString(), process.ExitCode);
        }
        finally { ClaudeCodeSession.Kill(process); }
    }
}
