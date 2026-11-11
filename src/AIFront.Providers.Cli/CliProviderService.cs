using AIFront.Core;
using Gcli = GameChat.Cli;

namespace AIFront.Providers.Cli;

public sealed class CliProviderService : IProviderService
{
    readonly IReadOnlyDictionary<string, string> hostCandidates;
    readonly Gcli.ICliProcessLauncher? processLauncher;

    public CliProviderService(IReadOnlyDictionary<string, string>? hostCandidates = null, Gcli.ICliProcessLauncher? processLauncher = null)
    {
        this.hostCandidates = hostCandidates == null ? new Dictionary<string, string>() : new Dictionary<string, string>(hostCandidates);
        this.processLauncher = processLauncher;
    }

    public static IReadOnlyList<ProviderDescriptor> Providers => CliSetupCatalog.Providers;

    public ProviderPath ResolvePath(string providerId, string? savedPath = null)
    {
        if (!string.IsNullOrWhiteSpace(savedPath))
            return DescribePath(NormalizePath(savedPath), ExecutablePathStatus.Saved, "Saved path");
        if (!Providers.Any(p => p.Id == providerId))
            return new("", ExecutablePathStatus.Unavailable, "Unsupported provider");
        var name = CliSetupCatalog.Command(providerId) + (PlatformCompatibility.IsWindows ? ".exe" : "");
        foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Take(256))
        {
            var fullDirectory = NormalizePath(directory);
            if (!Path.IsPathFullyQualified(fullDirectory))
                continue;
            var path = Path.Combine(fullDirectory, name);
            if (IsExecutable(path))
                return DescribePath(path, ExecutablePathStatus.Found, "PATH");
        }
        var defaults = CliSetupCatalog.DefaultPaths(providerId, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        foreach (var path in defaults)
            if (IsExecutable(path))
                return DescribePath(path, ExecutablePathStatus.Found, "Standard installation location");
        if (hostCandidates.TryGetValue(providerId, out var hostPath) && IsExecutable(NormalizePath(hostPath)))
            return DescribePath(NormalizePath(hostPath), ExecutablePathStatus.Found, "Host-provided location");
        return defaults.Count > 0
            ? DescribePath(defaults[0], ExecutablePathStatus.Expected, "Expected installation location")
            : new("", ExecutablePathStatus.Unavailable, "No installation found");
    }

    static ProviderPath DescribePath(string path, ExecutablePathStatus status, string source)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var comparison = PlatformCompatibility.IsWindows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var display = path;
        if (home.Length > 0 &&
            (path.Equals(home, comparison) ||
             path.StartsWith(home + Path.DirectorySeparatorChar, comparison) ||
             path.StartsWith(home + Path.AltDirectorySeparatorChar, comparison)))
            display = "~" + path[home.Length..];
        return new(path, status, source, display);
    }

    static string NormalizePath(string path)
    {
        var value = path.Trim();
        if (value.Length >= 2 && ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')))
            value = value[1..^1];
        if (value == "~" || value.StartsWith("~/", StringComparison.Ordinal) || value.StartsWith("~\\", StringComparison.Ordinal))
            value = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), value.Length > 2 ? value[2..] : "");
        return value;
    }

    static bool IsExecutable(string path)
    {
        try
        {
            if (!Path.IsPathFullyQualified(path) || !File.Exists(path))
                return false;
            return PlatformCompatibility.IsWindows ? Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase)
                : PlatformCompatibility.IsExecutable(path);
        }
        catch { return false; }
    }

    public async Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) =>
        (await CheckSetupAsync(config, cancellationToken)).Readiness;

    public async Task<ProviderSetupResult> CheckSetupAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var provider = Providers.FirstOrDefault(p => p.Id == config.ProviderId);
        if (provider == null)
            return new(SetupReadiness.Unavailable, "Choose a supported provider.");
        var path = NormalizePath(config.Path);
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            return new(SetupReadiness.NeedsSetup, "Enter the client file location. Use the optional Find the client’s location step if automatic discovery missed it.");
        if (!File.Exists(path))
            return new(SetupReadiness.NeedsSetup, "No client was found at this location. Follow the installation step or paste its existing file location, then try again.");
        if (!IsExecutable(path))
            return new(SetupReadiness.NeedsSetup, "This file cannot be run as a CLI executable. Select the executable installed by the provider and check its permissions.");
        try
        {
            ProviderSetupResult result;
            if (config.ProviderId == "codex")
            {
                var r = await Gcli.CodexReadinessCheck.CheckAsync(path, cancellationToken, processLauncher);
                result = r.Capability.Status != "experimental_unverified" ? Unsupported(provider)
                    : r.AuthMode == "chatgpt" && r.LoggedIn == true ? new(SetupReadiness.Ready)
                    : new(SetupReadiness.NeedsSetup, "ChatGPT sign-in was not verified. Follow Sign in with your account below using your ChatGPT account, then try again. API-key login is not accepted.");
            }
            else if (config.ProviderId == "claude")
            {
                var r = await Gcli.ClaudeReadinessCheck.CheckAsync(path, cancellationToken, processLauncher);
                result = r.Capability.Status != "experimental_unverified" ? Unsupported(provider)
                    : r.AuthMode == "claude.ai" && r.LoggedIn == true ? new(SetupReadiness.Ready)
                    : r.LoggedIn == null ? new(SetupReadiness.UnknownAuth)
                    : new(SetupReadiness.NeedsSetup, "Claude subscription sign-in was not verified. Follow Sign in with your account below using your Claude subscription, then try again. Console or API billing is not accepted.");
            }
            else
            {
                var capability = config.ProviderId == "antigravity"
                    ? await new Gcli.AntigravitySession(path, processLauncher: processLauncher).CheckAsync(cancellationToken)
                    : await new Gcli.CopilotSession(path, processLauncher: processLauncher).CheckAsync(cancellationToken);
                result = capability.Status == "experimental_unverified" ? new(SetupReadiness.UnknownAuth) : Unsupported(provider);
            }
            cancellationToken.ThrowIfCancellationRequested();
            return result;
        }
        catch (OperationCanceledException) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Unsupported(provider);
        }
    }

    static ProviderSetupResult Unsupported(ProviderDescriptor provider) => new(SetupReadiness.Unavailable,
        $"{provider.Name}’s client could not be checked or needs an update. Follow the installation step below to install the latest client, sign in and check its file location, then try again.");
    public IChatSession CreateSession(ProviderConfig config) => new Bridge(config.ProviderId switch
    {
        "codex" => new Gcli.CodexSession(config.Path, true, processLauncher),
        "antigravity" => new Gcli.AntigravitySession(config.Path, true, processLauncher),
        "copilot" => new Gcli.CopilotSession(config.Path, true, processLauncher),
        "claude" => new Gcli.ClaudeCodeSession(config.Path, true, processLauncher),
        _ => throw new ArgumentException("Unknown provider.", nameof(config))
    });
    sealed class Bridge(Gcli.IChatSession inner) : IChatSession
    {
        public Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default) =>
            inner.SendAsync(requestId, new Gcli.ChatRequest(request.Message, 0, request.Context.Json, request.Context.Guidance, request.History.Select(t => new Gcli.ChatTurn(t.User, t.Assistant)).ToArray(), request.ResponseFormat), e => onEvent(new(e.RequestId, e.Kind, e.Text)), cancellationToken);
        public void Cancel(string requestId) => inner.Cancel(requestId);
    }
}
