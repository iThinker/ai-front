using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AIFront.Core;
using AIFront.Credentials;

namespace AIFront.Providers.Poe;

public sealed class PoeProviderService : IProviderService, IAccountProviderService, IModelProviderService
{
    public static ProviderDescriptor Descriptor => new("poe", "Poe", "poe", "Continue with your Poe account, then choose a text model. Requests use your Poe points; model availability and pricing vary.", [new("Poe account and usage", "https://poe.com/settings")], SetupKind: ProviderSetupKind.Account, UsageUrl: "https://poe.com/settings");

    readonly HttpClient http;
    readonly ICredentialStore store;
    readonly PoeAuthorization authorization;
    TaskCompletionSource<ProviderSetupResult>? completion;
    string? savedRevision;

    public PoeProviderService(HttpClient http, string clientId, string redirectUri, ICredentialStore? store = null)
    {
        this.http = http;
        this.store = store ?? new NativeCredentialStore("Poe", "AI-front-auth-probe:" + clientId);
        authorization = new(http, clientId, redirectUri, async (credential, ct) =>
        {
            await using var lease = await this.store.AcquireAsync(ct);
            await this.store.WriteAsync(JsonSerializer.Serialize(credential), ct);
            savedRevision = Revision(credential.ApiKey);
        });
    }

    public async Task<bool> CompleteCallbackAsync(IReadOnlyDictionary<string, string[]> query)
    {
        var attempt = completion;
        var saved = await authorization.CompleteAsync(query);
        if (!ReferenceEquals(attempt, completion)) return saved;
        if (saved) attempt?.TrySetResult(new(SetupReadiness.Ready, ConnectionId: savedRevision));
        else if (authorization.Status.Phase == "error") attempt?.TrySetResult(new(SetupReadiness.NeedsSetup, authorization.Status.Message));
        return saved;
    }

    public async Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string providerId, CancellationToken cancellationToken = default)
    {
        var credential = await CredentialAsync(cancellationToken);
        return credential is null ? [] : [new(credential.Revision, "Poe account", credential.Valid)];
    }

    public async Task<AccountSignInAttempt> BeginSignInAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default)
    {
        completion?.TrySetCanceled();
        completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var current = completion;
        var url = await authorization.BeginAsync();
        var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        lifetime.CancelAfter(TimeSpan.FromMinutes(5));
        var registration = lifetime.Token.Register(() => CancelSignIn(current));
        _ = current.Task.ContinueWith(_ =>
        {
            registration.Dispose();
            lifetime.Dispose();
        }, TaskScheduler.Default);
        return new(url, current.Task, () => CancelSignIn(current));
    }

    void CancelSignIn(TaskCompletionSource<ProviderSetupResult> attempt)
    {
        if (!ReferenceEquals(completion, attempt)) return;
        _ = authorization.CancelAsync();
        attempt.TrySetResult(new(SetupReadiness.NeedsSetup, "Poe sign-in cancelled."));
    }

    public async Task<ProviderDisconnectResult> DisconnectAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default)
    {
        await authorization.ForgetAsync(async () =>
        {
            await using var lease = await store.AcquireAsync(cancellationToken);
            var credential = await ReadCredentialAsync(cancellationToken);
            if (accountId is null || accountId == credential?.Revision) await store.DeleteAsync(cancellationToken);
        });
        return new("Local credential forgotten. Revoke the key at Poe to remove provider access.");
    }

    public async Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => (await CheckSetupAsync(config, cancellationToken)).Readiness;
    public async Task<ProviderSetupResult> CheckSetupAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        var credential = await CredentialAsync(cancellationToken);
        if (credential is null || !credential.Valid) return new(SetupReadiness.NeedsSetup, "Connect or reconnect your Poe account.");
        if (config.ConnectionId is not null && config.ConnectionId != credential.Revision)
            return new(SetupReadiness.NeedsSetup, "The Poe account changed. Open its saved connection to start a new conversation.");
        return new(SetupReadiness.Ready, ConnectionId: credential.Revision);
    }

    public IChatSession CreateSession(ProviderConfig config) => new PoeSession(this, http, config);

    internal async Task<string> ApiKeyAsync(string? revision, CancellationToken ct)
    {
        var credential = await CredentialAsync(ct);
        if (credential is null || !credential.Valid || revision != credential.Revision)
            throw new PoeFailure("Your Poe connection changed or expired. Reconnect in Settings and start a new conversation.", ChatErrorCode.AuthenticationRequired);
        return credential.Key;
    }

    async Task<StoredCredential?> CredentialAsync(CancellationToken ct)
    {
        await using var lease = await store.AcquireAsync(ct);
        return await ReadCredentialAsync(ct);
    }

    async Task<StoredCredential?> ReadCredentialAsync(CancellationToken ct)
    {
        var json = await store.ReadAsync(ct);
        if (json is null) return null;
        try
        {
            var value = JsonSerializer.Deserialize<PoeCredential>(json);
            if (string.IsNullOrWhiteSpace(value?.ApiKey)) return null;
            var revision = Revision(value.ApiKey);
            return new(value.ApiKey, revision, value.ExpiresAt is null || value.ExpiresAt > DateTimeOffset.UtcNow);
        }
        catch (JsonException) { return null; }
    }
    static string Revision(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    sealed record StoredCredential(string Key, string Revision, bool Valid);

    public bool RequiresModelSelection(string providerId) => true;

    public async Task<IReadOnlyList<ProviderModel>> GetModelsAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.poe.com/v1/models");
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Poe's model catalog is unavailable. Try again.");
        var json = await PoeProtocol.ReadBoundedAsync(await response.Content.ReadAsStreamAsync(cancellationToken), 8_388_608, cancellationToken);
        using var document = JsonDocument.Parse(json);
        var models = new List<ProviderModel>();
        foreach (var model in document.RootElement.GetProperty("data").EnumerateArray())
        {
            if (model.ValueKind != JsonValueKind.Object || !model.TryGetProperty("architecture", out var architecture) || !HasText(architecture, "input_modalities") || !HasText(architecture, "output_modalities")) continue;
            var id = PoeProtocol.String(model, "id");
            if (string.IsNullOrWhiteSpace(id) || id.Length > 256) continue;
            model.TryGetProperty("pricing", out var pricing);
            var prompt = PoeProtocol.String(pricing, "prompt");
            var output = PoeProtocol.String(pricing, "completion");
            var perRequest = PoeProtocol.String(pricing, "request");
            var price = prompt is null && output is null && perRequest is null ? "Price unavailable; this does not mean free." : "Poe reports usage-based pricing. Requests use your Poe points.";
            models.Add(new(id, id, price, Metadata(model, "description", 2000), Metadata(model, "owned_by", 160)));
        }
        return models;
    }
    static string? Metadata(JsonElement model, string key, int limit)
    {
        var value = PoeProtocol.String(model, key);
        if (value is null) return null;
        var text = new StringBuilder(Math.Min(value.Length, limit));
        var pendingSpace = false;
        foreach (var character in value)
        {
            if (char.IsWhiteSpace(character) || char.IsControl(character))
            {
                pendingSpace = text.Length > 0;
                continue;
            }
            if (char.GetUnicodeCategory(character) == System.Globalization.UnicodeCategory.Format) continue;
            if (pendingSpace && text.Length < limit) text.Append(' ');
            pendingSpace = false;
            if (text.Length == limit) break;
            text.Append(character);
        }
        if (text.Length > 0 && char.IsHighSurrogate(text[^1])) text.Length--;
        return text.Length == 0 ? null : text.ToString().TrimEnd();
    }
    static bool HasText(JsonElement architecture, string key) => architecture.ValueKind == JsonValueKind.Object && architecture.TryGetProperty(key, out var values) && values.ValueKind == JsonValueKind.Array && values.EnumerateArray().Any(value => value.ValueKind == JsonValueKind.String && value.GetString() == "text");
}

sealed class PoeFailure(string message, ChatErrorCode code = ChatErrorCode.ResponseIncomplete) : Exception(message)
{
    public ChatErrorCode Code { get; } = code;
}
