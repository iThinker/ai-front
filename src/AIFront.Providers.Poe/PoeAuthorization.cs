using System.Security.Cryptography;
using System.Text;
using System.Text.Json;


namespace AIFront.Providers.Poe;

public sealed record PoeCredential(string ApiKey, DateTimeOffset? ExpiresAt);
public sealed record ProbeStatus(string Phase, string Message, DateTimeOffset? ExpiresAt);

public sealed class PoeAuthorization(HttpClient http, string clientId, string redirectUri,
    Func<PoeCredential, CancellationToken, Task> save, TimeProvider? clock = null)
{
    readonly TimeProvider time = clock ?? TimeProvider.System;
    readonly SemaphoreSlim gate = new(1, 1);
    Pending? pending;
    CancellationTokenSource? activeCancellation;
    ProbeStatus status = new("ready", "Ready to connect. No inference requests are available.", null);
    public ProbeStatus Status => pending is { } attempt && time.GetUtcNow() >= attempt.Deadline
        ? new("error", "Connection expired. Please try again.", null) : Volatile.Read(ref status);
    sealed record Pending(string State, string Verifier, DateTimeOffset Deadline, CancellationTokenSource Cancellation);
    static string RandomToken() => Base64Url(RandomNumberGenerator.GetBytes(32));

    static string Base64Url(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    static string AddQuery(string url, Dictionary<string, string?> values) => url + "?" + string.Join("&", values.Select(pair => Uri.EscapeDataString(pair.Key) + "=" + Uri.EscapeDataString(pair.Value ?? "")));

    public async Task<string> BeginAsync()
    {
        await gate.WaitAsync();
        try
        {
            activeCancellation?.Cancel();
            var verifier = RandomToken();
            pending = new(RandomToken(), verifier, time.GetUtcNow().AddMinutes(5), new(TimeSpan.FromMinutes(5)));
            activeCancellation = pending.Cancellation;
            status = new("waiting", "Approve or deny in the Poe tab. This attempt expires in five minutes.", null);
            return AddQuery("https://poe.com/oauth/authorize", new Dictionary<string, string?>
            {
                ["client_id"] = clientId, ["redirect_uri"] = redirectUri, ["response_type"] = "code",
                ["scope"] = "apikey:create", ["state"] = pending.State,
                ["code_challenge"] = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
                ["code_challenge_method"] = "S256"
            });
        }
        finally { gate.Release(); }
    }

    public async Task CancelAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (activeCancellation is null) return;
            activeCancellation?.Cancel();
            pending = null;
            activeCancellation = null;
            status = new("ready", "Connection cancelled. You can try again.", null);
        }
        finally { gate.Release(); }
    }

    public async Task ForgetAsync(Func<Task> forget)
    {
        await gate.WaitAsync();
        try
        {
            activeCancellation?.Cancel();
            activeCancellation = null;
            pending = null;
            await forget();
            status = new("ready", "Local credential forgotten. Revoke the key at Poe to remove provider access.", null);
        }
        finally { gate.Release(); }
    }

    public async Task<bool> CompleteAsync(IReadOnlyDictionary<string, string[]> query)
    {
        Pending attempt;
        await gate.WaitAsync();
        try
        {
            if (pending is null || query.Any(pair => pair.Value.Length != 1) ||
                !query.TryGetValue("state", out var supplied) || supplied[0] != pending.State)
                return false;
            attempt = pending;
            pending = null;
            if (time.GetUtcNow() >= attempt.Deadline || attempt.Cancellation.IsCancellationRequested)
            {
                activeCancellation = null;
                status = new("error", "Connection expired. Please try again.", null);
                return false;
            }
            if (query.ContainsKey("error"))
            {
                activeCancellation = null;
                status = new("error", "Poe did not authorize this connection. You can try again.", null);
                return false;
            }
            if (!query.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code[0]) || code[0].Length > 4096)
            {
                activeCancellation = null;
                status = new("error", "The callback was incomplete. Please try again.", null);
                return false;
            }
            status = new("exchanging", "Completing the protected connection…", null);
        }
        finally { gate.Release(); }

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(attempt.Cancellation.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.poe.com/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "authorization_code", ["client_id"] = clientId,
                    ["redirect_uri"] = redirectUri, ["code"] = query["code"][0], ["code_verifier"] = attempt.Verifier
                })
            };
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var buffer = new MemoryStream();
            var bytes = new byte[4096];
            int count;
            while ((count = await stream.ReadAsync(bytes, timeout.Token)) > 0)
            {
                if (buffer.Length + count > 65536) throw new InvalidDataException();
                buffer.Write(bytes, 0, count);
            }
            using var document = JsonDocument.Parse(buffer.ToArray());
            var root = document.RootElement;
            var key = root.GetProperty("api_key").GetString();
            if (string.IsNullOrWhiteSpace(key) || key.Length > 16384) throw new InvalidDataException();
            var expiry = root.GetProperty("api_key_expires_in");
            DateTimeOffset? expires = expiry.ValueKind == JsonValueKind.Null ? null : time.GetUtcNow().AddSeconds(expiry.GetDouble());
            if (expires <= time.GetUtcNow()) throw new InvalidDataException();
            await gate.WaitAsync(timeout.Token);
            try
            {
                timeout.Token.ThrowIfCancellationRequested();
                await save(new(key, expires), timeout.Token);
                status = new("connected", "Credential saved in protected local storage. No inference was performed.", expires);
                activeCancellation = null;
            }
            finally { gate.Release(); }
            return true;
        }
        catch (Exception)
        {
            await gate.WaitAsync();
            try
            {
                if (!attempt.Cancellation.IsCancellationRequested) status = new("error", "Connection could not be saved. Please retry; provider details are withheld to protect credentials.", null);
                if (ReferenceEquals(activeCancellation, attempt.Cancellation)) activeCancellation = null;
            }
            finally { gate.Release(); }
            return false;
        }
    }
}
