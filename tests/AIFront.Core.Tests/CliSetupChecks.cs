using AIFront.Core;
using AIFront.Providers.Cli;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

static class CliSetupChecks
{
    public static async Task RunAsync()
    {
        var directory = Path.Combine(Path.GetTempPath(), "aifront-setup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var priorPath = Environment.GetEnvironmentVariable("PATH");
        try
        {
            var service = new CliProviderService();
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var homePath = Path.Combine(home, "Owner's AI client", "codex");
            var displayPath = service.ResolvePath("codex", homePath);
            Check(displayPath.Path == homePath && displayPath.DisplayPath == Path.Combine("~", "Owner's AI client", "codex"), "saved home paths must display with tilde while retaining the absolute executable path");
            var neighborPath = home + "-other" + Path.DirectorySeparatorChar + "codex";
            Check(service.ResolvePath("codex", neighborPath).DisplayPath == neighborPath, "home abbreviation must respect a directory boundary");
            Check(service.ResolvePath("codex", home).DisplayPath == "~", "the home directory itself must abbreviate to tilde");
            var missing = Path.Combine(directory, "missing");
            var result = await service.CheckSetupAsync(new("codex", missing));
            Check(result.Readiness == SetupReadiness.NeedsSetup && result.Error?.Contains("No client was found") == true, "missing executable needs an actionable install/path error");
            Check(service.ResolvePath("codex", missing).Path == missing, "saved path must take precedence over automatic discovery");
            var relative = await service.CheckSetupAsync(new("codex", "codex"));
            Check(relative.Readiness == SetupReadiness.NeedsSetup && relative.Error?.Contains("client file location", StringComparison.OrdinalIgnoreCase) == true, "relative executable needs a path correction");
            using var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            try
            {
                await service.CheckSetupAsync(new("codex", missing), cancelled.Token);
                throw new Exception("cancelled setup check did not cancel");
            }
            catch (OperationCanceledException) { }
            foreach (var provider in CliProviderService.Providers)
                Check(provider.Setup is { Steps.Count: >= 3 } guide && guide.Steps[0].Command != null && guide.Steps[1].Command != null && guide.FindPathCommand.Length > 0 && !string.IsNullOrWhiteSpace(guide.TerminalHelp), "every installed-client provider requires terminal, install, login and path guidance");
            var executable = Path.Combine(directory, OperatingSystem.IsWindows() ? "codex.exe" : "codex");
            var fixtureDirectory = Path.Combine(AppContext.BaseDirectory, "CliFixture");
            var fixtureName = OperatingSystem.IsWindows() ? "AIFront.CliFixture.exe" : "AIFront.CliFixture";
            foreach (var file in Directory.GetFiles(fixtureDirectory))
                File.Copy(file, Path.GetFileName(file) == fixtureName ? executable : Path.Combine(directory, Path.GetFileName(file)));
            if (!OperatingSystem.IsWindows())
            {
                var dotnet = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "../../../dotnet"));
                var assembly = Path.Combine(directory, "AIFront.CliFixture.dll");
                static string Quote(string value) => "'" + value.Replace("'", "'\\''") + "'";
                await File.WriteAllTextAsync(executable, $"#!/bin/sh\nexec {Quote(dotnet)} {Quote(assembly)} \"$@\"\n");
            }
            await WriteCodexAsync(executable, "Not logged in", 1);
            Environment.SetEnvironmentVariable("PATH", directory);
            var detected = service.ResolvePath("codex");
            Check(detected.Path == executable && detected.Status == ExecutablePathStatus.Found && detected.Source == "PATH", "PATH discovery must find runnable executables without invoking them and retain their absolute paths");
            var quoted = service.ResolvePath("codex", "\"" + executable + "\"");
            Check(quoted.Path == executable, "quoted full executable path must normalize");
            Check(service.ResolvePath("codex", "~/aifront-test-missing").Path == Path.Combine(home, "aifront-test-missing"), "tilde path must expand without shell execution");
            Check(service.ResolvePath("codex", Path.Combine("~", "Owner's AI client", "codex")).Path == homePath, "manually entered tilde paths must canonicalize before configuration comparison");
            var signedOut = await service.CheckSetupAsync(new("codex", executable));
            Check(signedOut.Readiness == SetupReadiness.NeedsSetup && signedOut.Error?.Contains("Sign in with your account") == true, "signed-out Codex must receive actionable ChatGPT sign-in instructions");
            await WriteCodexAsync(executable, "Logged in using ChatGPT", 0);
            Check((await service.CheckSetupAsync(new("codex", executable))).Readiness == SetupReadiness.Ready, "local ChatGPT login fixture should be ready");
            await WriteCodexAsync(executable, "Logged in using an API key", 0);
            Check((await service.CheckSetupAsync(new("codex", executable))).Readiness == SetupReadiness.NeedsSetup, "API-key fixture must not satisfy ChatGPT setup");
            await CheckNativeCancellationAsync(executable);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                Check(service.ResolvePath("codex").Path != executable, "non-executable PATH file must not be detected");
                Check((await service.CheckSetupAsync(new("codex", executable))).Error?.Contains("cannot be run") == true, "manual non-executable file needs a permissions/path error");
            }
            Environment.SetEnvironmentVariable("PATH", "");
            var fallback = service.ResolvePath("antigravity");
            var expectedFallback = OperatingSystem.IsWindows()
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "agy", "bin", "agy.exe")
                : Path.Combine(home, ".local", "bin", "agy");
            Check(fallback.Path == expectedFallback || fallback.Status == ExecutablePathStatus.Found, "missing CLI must suggest its documented platform default");
            if (fallback.Status == ExecutablePathStatus.Expected)
                Check(!File.Exists(fallback.Path), "expected installation path must not claim an installed binary");
        }
        finally
        {
            Environment.SetEnvironmentVariable("PATH", priorPath);
            await DeleteFixtureDirectoryAsync(directory);
        }
    }

    static async Task DeleteFixtureDirectoryAsync(string directory)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                Directory.Delete(directory, true);
                return;
            }
            catch (Exception error) when (OperatingSystem.IsWindows()
                && (error is IOException or UnauthorizedAccessException)
                && elapsed.Elapsed < TimeSpan.FromSeconds(5))
            {
                await Task.Delay(25);
            }
        }
    }

    static async Task CheckNativeCancellationAsync(string executable)
    {
        await WriteCodexAsync(executable, "Logged in using ChatGPT", 0, hangOnSend: true, spawnChild: true);
        var marker = Path.Combine(Path.GetDirectoryName(executable)!, "send.started");
        var events = new List<GameChat.Cli.ChatEvent>();
        var session = new GameChat.Cli.CodexSession(executable, true);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var send = session.SendAsync("native-cancel", new GameChat.Cli.ChatRequest("Offline cancellation check", 0), events.Add, timeout.Token);
        Process? child = null;
        Process? descendant = null;
        try
        {
            var started = Stopwatch.StartNew();
            while (!File.Exists(marker) && !send.IsCompleted && started.Elapsed < TimeSpan.FromSeconds(10))
                await Task.Delay(25);
            Check(File.Exists(marker), "native fixture must reach the provider send before cancellation");
            child = Process.GetProcessById(int.Parse(await File.ReadAllTextAsync(marker)));
            Check(!child.HasExited, "native fixture must be running before cancellation");
            var descendantMarker = Path.Combine(Path.GetDirectoryName(executable)!, "send.child");
            descendant = Process.GetProcessById(int.Parse(await File.ReadAllTextAsync(descendantMarker)));
            Check(!descendant.HasExited, "native fixture descendant must be running before cancellation");
            session.Cancel("native-cancel");
            await send.WaitAsync(TimeSpan.FromSeconds(5));
            await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
            Check(events is [{ Kind: "cancelled", RequestId: "native-cancel" }], "native cancellation must emit exactly one cancelled terminal event");
            Check(child.HasExited, "native cancellation must leave no owned provider process running");
            await descendant.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
            Check(descendant.HasExited, "native cancellation must terminate owned descendants");
        }
        finally
        {
            timeout.Cancel();
            try
            {
                if (child is { HasExited: false })
                    child.Kill(entireProcessTree: true);
                await send.WaitAsync(TimeSpan.FromSeconds(5));
                if (child != null)
                    await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
            }
            finally
            {
                if (descendant is { HasExited: false }) descendant.Kill(entireProcessTree: true);
                descendant?.Dispose();
                child?.Dispose();
            }
        }
    }

    static async Task WriteCodexAsync(string path, string loginStatus, int exitCode, bool hangOnSend = false, bool spawnChild = false)
    {
        await File.WriteAllTextAsync(Path.Combine(Path.GetDirectoryName(path)!, "fixture.json"),
            JsonSerializer.Serialize(new { LoginStatus = loginStatus, LoginExitCode = exitCode, HangOnSend = hangOnSend, SpawnChild = spawnChild }));
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
