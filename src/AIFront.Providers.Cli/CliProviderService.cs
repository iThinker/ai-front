using AIFront.Core;
using Gcli = GameChat.Cli;

namespace AIFront.Providers.Cli;

public sealed class CliProviderService : IProviderService
{
    public static IReadOnlyList<ProviderDescriptor> Providers
    {
        get;
    } = new ProviderDescriptor[]
    {
        new("codex", "Codex", "codex", "Install the official Codex CLI and sign in with a ChatGPT account that includes Codex access. Enter its executable path.", new[] { new ProviderLink("Codex setup", "https://developers.openai.com/codex/cli/") }),
        new("antigravity", "Antigravity", "antigravity", "Install the official Antigravity CLI and sign in with an account that has CLI access. Enter its executable path. Authentication cannot be verified here.", new[] { new ProviderLink("Antigravity", "https://antigravity.google/docs/getting-started?tab=cli") }),
        new("copilot", "Copilot", "copilot", "Install the official Copilot CLI and sign in with a GitHub account that has Copilot access. Enter its executable path. Authentication cannot be verified here.", new[] { new ProviderLink("Copilot CLI", "https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/authenticate-copilot-cli") }),
        new("claude", "Claude", "claude", "Install the official Claude Code CLI and sign in with an account that includes Claude Code access. A Claude Desktop login alone may not include that access. Enter its executable path.", new[] { new ProviderLink("Claude Code", "https://code.claude.com/docs/en/setup") })
    };
    public async Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(config.Path) || !Path.IsPathFullyQualified(config.Path))
            return SetupReadiness.NeedsSetup;
        try
        {
            if (config.ProviderId == "codex")
            {
                var r = await Gcli.CodexReadinessCheck.CheckAsync(config.Path, cancellationToken);
                if (r.Capability.Status != "experimental_unverified")
                    return SetupReadiness.Unavailable;
                return r.AuthMode == "chatgpt" && r.LoggedIn == true ? SetupReadiness.Ready : SetupReadiness.NeedsSetup;
            }
            if (config.ProviderId == "claude")
            {
                var r = await Gcli.ClaudeReadinessCheck.CheckAsync(config.Path, cancellationToken);
                if (r.Capability.Status != "experimental_unverified")
                    return SetupReadiness.Unavailable;
                return r.AuthMode == "claude.ai" && r.LoggedIn == true ? SetupReadiness.Ready : r.LoggedIn == null ? SetupReadiness.UnknownAuth : SetupReadiness.NeedsSetup;
            }
            var cap = config.ProviderId switch
            {
                "antigravity" => await new Gcli.AntigravitySession(config.Path).CheckAsync(cancellationToken),
                "copilot" => await new Gcli.CopilotSession(config.Path).CheckAsync(cancellationToken),
                _ => null
            };
            return cap?.Status == "experimental_unverified" ? SetupReadiness.UnknownAuth : SetupReadiness.Unavailable;
        }
        catch (OperationCanceledException) { throw; }
        catch { return SetupReadiness.Unavailable; }
    }
    public IChatSession CreateSession(ProviderConfig config) => new Bridge(config.ProviderId switch
    {
        "codex" => new Gcli.CodexSession(config.Path, true),
        "antigravity" => new Gcli.AntigravitySession(config.Path, true),
        "copilot" => new Gcli.CopilotSession(config.Path, true),
        "claude" => new Gcli.ClaudeCodeSession(config.Path, true),
        _ => throw new ArgumentException("Unknown provider.", nameof(config))
    });
    sealed class Bridge(Gcli.IChatSession inner) : IChatSession
    {
        public Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default) =>
            inner.SendAsync(requestId, new Gcli.ChatRequest(request.Message, 0, request.Context.Json, request.Context.Guidance, request.History.Select(t => new Gcli.ChatTurn(t.User, t.Assistant)).ToArray()), e => onEvent(new(e.RequestId, e.Kind, e.Text)), cancellationToken);
        public void Cancel(string requestId) => inner.Cancel(requestId);
    }
}
