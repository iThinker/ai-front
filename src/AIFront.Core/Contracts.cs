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
public sealed record ProviderDescriptor(string Id, string Name, string IconKey, string Instructions, IReadOnlyList<ProviderLink> Links, bool AttachmentsSupported = false);
public sealed record ProviderConfig(string ProviderId, string Path);
public sealed record ContextSnapshot(string Json, string Guidance = "");
public sealed record ChatTurn(string User, string Assistant);
public sealed record ChatRequest(string Message, ContextSnapshot Context, IReadOnlyList<ChatTurn> History);
public sealed record ChatEvent(string RequestId, string Kind, string Text = "");
public sealed record ChatMessage(string Role, string Text);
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
    Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default);
    IChatSession CreateSession(ProviderConfig config);
}
public sealed record AiFrontState(Screen Screen, IReadOnlyList<ProviderDescriptor> Providers, ProviderDescriptor? Candidate, ProviderDescriptor? ActiveProvider, string CandidatePath, SetupReadiness Readiness, IReadOnlyList<ChatMessage> Messages, string Draft, bool IsWaiting, string? Error, bool CanRetry, bool AttachmentsSupported);
