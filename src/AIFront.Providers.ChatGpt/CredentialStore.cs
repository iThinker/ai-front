namespace AIFront.Providers.ChatGpt;

public interface IChatGptCredentialStore
{
    ValueTask<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken = default) => CredentialStoreLease.AcquireAsync(this, cancellationToken);
    Task<string?> ReadAsync(CancellationToken cancellationToken = default);
    Task WriteAsync(string value, CancellationToken cancellationToken = default);
}

public sealed class NativeCredentialStore(string applicationId = "AI-front") : IChatGptCredentialStore
{
    readonly Credentials.NativeCredentialStore store = new("ChatGPT", applicationId);

    public ValueTask<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken = default) => store.AcquireAsync(cancellationToken);
    public Task<string?> ReadAsync(CancellationToken cancellationToken = default) => store.ReadAsync(cancellationToken);
    public Task WriteAsync(string value, CancellationToken cancellationToken = default) => store.WriteAsync(value, cancellationToken);
    public Task DeleteAsync(CancellationToken cancellationToken = default) => store.DeleteAsync(cancellationToken);
}

static class CredentialStoreLease
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IChatGptCredentialStore, SemaphoreSlim> gates = new();
    public static async ValueTask<IAsyncDisposable> AcquireAsync(IChatGptCredentialStore store, CancellationToken ct)
    {
        var gate = gates.GetValue(store, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        return new Lease(gate);
    }
    sealed class Lease(SemaphoreSlim gate) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() { gate.Release(); return ValueTask.CompletedTask; }
    }
}
