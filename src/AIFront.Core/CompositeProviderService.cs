namespace AIFront.Core;

public sealed class CompositeProviderService(IReadOnlyDictionary<string, IProviderService> providers) : IProviderService, IAccountProviderService, IModelProviderService
{
    IProviderService Provider(string id) => providers.TryGetValue(id, out var provider) ? provider : throw new ArgumentException("Unknown provider.", nameof(id));
    IAccountProviderService Account(string id) => (IAccountProviderService)Provider(id);
    public bool RequiresModelSelection(string providerId) => Provider(providerId) is IModelProviderService models && models.RequiresModelSelection(providerId);
    public Task<IReadOnlyList<ProviderModel>> GetModelsAsync(ProviderConfig config, CancellationToken cancellationToken = default) => ((IModelProviderService)Provider(config.ProviderId)).GetModelsAsync(config, cancellationToken);
    public ProviderPath ResolvePath(string providerId, string? savedPath = null) => Provider(providerId).ResolvePath(providerId, savedPath);
    public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Provider(config.ProviderId).CheckAsync(config, cancellationToken);
    public Task<ProviderSetupResult> CheckSetupAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Provider(config.ProviderId).CheckSetupAsync(config, cancellationToken);
    public IChatSession CreateSession(ProviderConfig config) => Provider(config.ProviderId).CreateSession(config);
    public Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string providerId, CancellationToken cancellationToken = default) => Account(providerId).ListAccountsAsync(providerId, cancellationToken);
    public Task<AccountSignInAttempt> BeginSignInAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default) => Account(providerId).BeginSignInAsync(providerId, accountId, cancellationToken);
    public Task<ProviderDisconnectResult> DisconnectAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default) => Account(providerId).DisconnectAsync(providerId, accountId, cancellationToken);
}
