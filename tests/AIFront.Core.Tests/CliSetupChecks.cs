using AIFront.Core;
using AIFront.Providers.Cli;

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
            if (OperatingSystem.IsWindows())
                return;
            var executable = Path.Combine(directory, "codex");
            await WriteCodexAsync(executable, "Not logged in", 1);
            Environment.SetEnvironmentVariable("PATH", directory);
            var detected = service.ResolvePath("codex");
            Check(detected.Path == executable && detected.DisplayPath == executable && detected.Status == ExecutablePathStatus.Found && detected.Source == "PATH", "PATH discovery must find runnable executables without invoking them and preserve external paths");
            var quoted = service.ResolvePath("codex", "\"" + executable + "\"");
            Check(quoted.Path == executable, "quoted full executable path must normalize");
            Check(service.ResolvePath("codex", "~/aifront-test-missing").Path == Path.Combine(home, "aifront-test-missing"), "tilde path must expand without shell execution");
            Check(service.ResolvePath("codex", "~/Owner's AI client/codex").Path == homePath, "manually entered tilde paths must canonicalize before configuration comparison");
            var signedOut = await service.CheckSetupAsync(new("codex", executable));
            Check(signedOut.Readiness == SetupReadiness.NeedsSetup && signedOut.Error?.Contains("Sign in with your account") == true, "signed-out Codex must receive actionable ChatGPT sign-in instructions");
            await WriteCodexAsync(executable, "Logged in using ChatGPT", 0);
            Check((await service.CheckSetupAsync(new("codex", executable))).Readiness == SetupReadiness.Ready, "local ChatGPT login fixture should be ready");
            await WriteCodexAsync(executable, "Logged in using an API key", 0);
            Check((await service.CheckSetupAsync(new("codex", executable))).Readiness == SetupReadiness.NeedsSetup, "API-key fixture must not satisfy ChatGPT setup");
            File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            Check(service.ResolvePath("codex").Path != executable, "non-executable PATH file must not be detected");
            Check((await service.CheckSetupAsync(new("codex", executable))).Error?.Contains("cannot be run") == true, "manual non-executable file needs a permissions/path error");
            Environment.SetEnvironmentVariable("PATH", "");
            var fallback = service.ResolvePath("antigravity");
            Check(fallback.Path == Path.Combine(home, ".local", "bin", "agy") || fallback.Status == ExecutablePathStatus.Found, "missing CLI must suggest its documented platform default");
            if (fallback.Status == ExecutablePathStatus.Expected)
                Check(!File.Exists(fallback.Path) && fallback.DisplayPath == Path.Combine("~", ".local", "bin", "agy"), "expected home path must display with tilde without claiming an installed binary");
        }
        finally
        {
            Environment.SetEnvironmentVariable("PATH", priorPath);
            Directory.Delete(directory, true);
        }
    }

    static async Task WriteCodexAsync(string path, string loginStatus, int exitCode)
    {
        if (OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException();
        await File.WriteAllTextAsync(path, $$"""
            #!/bin/sh
            case "$1" in
              --version) printf '%s\n' 'codex-cli 0.163.0' ;;
              exec) printf '%s\n' '--json --ephemeral --ignore-user-config --skip-git-repo-check --sandbox --disable' ;;
              login) printf '%s\n' '{{loginStatus}}'; exit {{exitCode}} ;;
              *) exit 99 ;;
            esac
            """);
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
