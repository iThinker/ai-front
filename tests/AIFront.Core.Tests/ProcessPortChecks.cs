using System.Text;
using AIFront.Core;
using AIFront.Providers.Cli;
using GameChat.Cli;

static class ProcessPortChecks
{
    public static async Task RunAsync()
    {
        var directory = Path.Combine(Path.GetTempPath(), "aifront-port-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, OperatingSystem.IsWindows() ? "codex.exe" : "codex");
        var previousKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        try
        {
            await File.WriteAllTextAsync(path, "Offline process-port fixture");
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            Environment.SetEnvironmentVariable("OPENAI_API_KEY", "must-not-reach-provider");
            var launcher = new ScriptedLauncher();
            var provider = new CliProviderService(processLauncher: launcher);
            var config = new ProviderConfig("codex", path);
            var readiness = await provider.CheckSetupAsync(config);
            Check(readiness.Readiness == SetupReadiness.Ready, "injected launcher must cover capability and account-mode checks");
            var events = new List<AIFront.Core.ChatEvent>();
            await provider.CreateSession(config).SendAsync("port", new AIFront.Core.ChatRequest("Native port request", new AIFront.Core.ContextSnapshot("{\"value\":42}"), []), events.Add);
            Check(events is [{ Kind: "completed", Text: "Native port response" }], "injected launcher must use the shared Codex decoder");
            Check(launcher.Starts.All(start => start.Executable == path && !start.Environment.ContainsKey("OPENAI_API_KEY")), "all launches must keep the exact executable and isolated environment");
            var inference = launcher.Starts.Single(start => start.Arguments.Contains("--sandbox"));
            Check(inference.Arguments.Contains("read-only") && inference.Arguments.Contains("forced_login_method=\"chatgpt\"") && inference.Arguments.Contains("shell_tool"), "native launches must preserve entitlement and no-tool flags");
            Check(launcher.Inputs.Any(input => input.Contains("Native port request") && input.Contains("42")), "bounded prompt and context must reach the process input stream");
            Check(!Directory.Exists(inference.WorkingDirectory), "owned inference workspace must be removed");
            var originalCalls = launcher.Starts.Count;
            var other = new ScriptedLauncher { LoginStatus = "Logged in using an API key" };
            var otherProvider = new CliProviderService(processLauncher: other);
            Check((await otherProvider.CheckSetupAsync(config)).Readiness == SetupReadiness.NeedsSetup, "native launcher cannot bypass account-mode rejection");
            Check(launcher.Starts.Count == originalCalls, "launchers must remain isolated between provider instances");
        }
        finally
        {
            Environment.SetEnvironmentVariable("OPENAI_API_KEY", previousKey);
            Directory.Delete(directory, true);
        }
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    sealed class ScriptedLauncher : ICliProcessLauncher
    {
        public string LoginStatus = "Logged in using ChatGPT";
        public List<CliProcessStart> Starts { get; } = [];
        public List<string> Inputs { get; } = [];

        public ICliProcess Start(CliProcessStart start)
        {
            Starts.Add(start);
            var output = "";
            var error = "";
            if (start.Arguments.SequenceEqual(["--version"])) output = "codex-cli 0.167.0\n";
            else if (start.Arguments.SequenceEqual(["exec", "--help"])) output = "--json --ephemeral --ignore-user-config --skip-git-repo-check --sandbox --disable\n";
            else if (start.Arguments.SequenceEqual(["login", "status"])) error = LoginStatus;
            else output = "{\"type\":\"thread.started\"}\n{\"type\":\"turn.started\"}\n{\"type\":\"item.completed\",\"item\":{\"type\":\"agent_message\",\"text\":\"Native port response\"}}\n{\"type\":\"turn.completed\"}\n";
            return new ScriptedProcess(output, error, input => Inputs.Add(input));
        }
    }

    sealed class ScriptedProcess(string output, string error, Action<string> completed) : ICliProcess
    {
        readonly MemoryStream input = new();
        StreamWriter? writer;
        public StreamReader StandardOutput { get; } = new(new MemoryStream(Encoding.UTF8.GetBytes(output)));
        public StreamReader StandardError { get; } = new(new MemoryStream(Encoding.UTF8.GetBytes(error)));
        public StreamWriter StandardInput => writer ??= new(input, new UTF8Encoding(false));
        public bool HasExited => true;
        public int ExitCode => 0;
        public Task WaitForExitAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
        public void Kill() { }
        public void Dispose()
        {
            writer?.Dispose();
            completed(Encoding.UTF8.GetString(input.ToArray()));
            StandardOutput.Dispose();
            StandardError.Dispose();
            input.Dispose();
        }
    }
}
