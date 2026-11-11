namespace AIFront.Core;

public enum Screen
{
    Launcher, Providers, Setup, Chat, Settings
}
public enum SetupReadiness
{
    Ready, NeedsSetup, Unavailable, UnknownAuth
}
public sealed record ProviderLink(string Label, string Url);
public sealed record ProviderSetupStep(string Title, string Text, string? Command = null, IReadOnlyList<string>? ExecutableArguments = null, string? AfterCommand = null);
public sealed record ProviderSetupGuide(string Platform, IReadOnlyList<ProviderSetupStep> Steps, string FindPathCommand, string PathHelp, string? TerminalHelp = null);
public enum ExecutablePathStatus
{
    Unavailable, Expected, Found, Saved, Explicit
}
public sealed record ProviderPath(string Path, ExecutablePathStatus Status, string Source, string? DisplayPath = null);
public sealed record ProviderSetupResult(SetupReadiness Readiness, string? Error = null, string? ConnectionId = null);
public enum ProviderSetupKind
{
    Executable, Account
}
public sealed record AccountSignInAttempt(string AuthorizationUrl, Task<ProviderSetupResult> Completion, Action Cancel);
public sealed record ProviderAccount(string Id, string Label, bool Connected);
public sealed record ProviderDisconnectResult(string? Warning = null);
public interface IAccountProviderService
{
    Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string providerId, CancellationToken cancellationToken = default);
    Task<AccountSignInAttempt> BeginSignInAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default);
    Task<ProviderDisconnectResult> DisconnectAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default);
}
public sealed record ProviderDescriptor(string Id, string Name, string IconKey, string Instructions, IReadOnlyList<ProviderLink> Links, bool AttachmentsSupported = false, ProviderSetupGuide? Setup = null, ProviderSetupKind SetupKind = ProviderSetupKind.Executable, string? UsageUrl = null);
public sealed record ProviderConfig(string ProviderId, string Path, string? ConnectionId = null, string? ModelId = null);
public sealed record ProviderModel(string Id, string DisplayName, string? PriceDescription = null, string? Description = null, string? Publisher = null);
public interface IModelProviderService
{
    bool RequiresModelSelection(string providerId);
    Task<IReadOnlyList<ProviderModel>> GetModelsAsync(ProviderConfig config, CancellationToken cancellationToken = default);
}
public sealed record ContextSnapshot(string Json, string Guidance = "");
public sealed record ChatTurn(string User, string Assistant);
public sealed record ChatRequest(string Message, ContextSnapshot Context, IReadOnlyList<ChatTurn> History, string ResponseFormat = "markdown");
public enum ChatErrorCode
{
    AuthenticationRequired, ModelAccessDenied, InsufficientCredits, RateLimited, InvalidRequest,
    ModelUnavailable, ProviderUnavailable, ConnectionFailed, ResponseIncomplete, ResponseTooLarge, ContextTooLarge
}
public sealed record ChatEvent(string RequestId, string Kind, string Text = "", string Format = "markdown", ChatErrorCode? ErrorCode = null);
public sealed record ChatMessage(string Role, string Text)
{
    public string Format { get; init; } = "plain_text";
    public string PlainText { get; init; } = Text;
}
public interface ISettingsStore
{
    Task<ProviderConfig?> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(ProviderConfig config, CancellationToken cancellationToken = default);
}
public interface IContextSource
{
    Task<ContextSnapshot> CaptureAsync(CancellationToken cancellationToken = default);
}
public interface IChatSession
{
    Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default);
    void Cancel(string requestId);
}
public interface IProviderService
{
    ProviderPath ResolvePath(string providerId, string? savedPath = null) => new(savedPath ?? "", string.IsNullOrWhiteSpace(savedPath) ? ExecutablePathStatus.Unavailable : ExecutablePathStatus.Saved, string.IsNullOrWhiteSpace(savedPath) ? "No installation found" : "Saved path");
    Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default);
    async Task<ProviderSetupResult> CheckSetupAsync(ProviderConfig config, CancellationToken cancellationToken = default) => new(await CheckAsync(config, cancellationToken));
    IChatSession CreateSession(ProviderConfig config);
}
public sealed record AiFrontState(Screen Screen, IReadOnlyList<ProviderDescriptor> Providers, ProviderDescriptor? Candidate, ProviderDescriptor? ActiveProvider, string CandidatePath, SetupReadiness Readiness, IReadOnlyList<ChatMessage> Messages, string Draft, bool IsWaiting, string? Error, bool CanRetry, bool AttachmentsSupported, ExecutablePathStatus CandidatePathStatus = ExecutablePathStatus.Unavailable, string CandidatePathSource = "", bool IsCheckingSetup = false, string? CandidatePathDisplay = null, IReadOnlyList<ProviderAccount>? Accounts = null, string? ActiveAccountLabel = null, IReadOnlyList<ProviderModel>? Models = null, bool IsChoosingModel = false, string? ActiveModelId = null);
