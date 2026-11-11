namespace AIFront.Credentials;

public interface ICredentialStore
{
    ValueTask<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken = default) => CredentialStoreLease.AcquireAsync(this, cancellationToken);
    Task<string?> ReadAsync(CancellationToken cancellationToken = default);
    Task WriteAsync(string value, CancellationToken cancellationToken = default);
    Task DeleteAsync(CancellationToken cancellationToken = default);
}

static class CredentialStoreLease
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ICredentialStore, SemaphoreSlim> gates = new();
    public static async ValueTask<IAsyncDisposable> AcquireAsync(ICredentialStore store, CancellationToken ct)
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
