using AIFront.Core;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AIFront.Providers.ChatGpt;

public sealed record ChatGptAccount(string Id, string Subject, string? Email, string ClientId, bool PlanUsageEnabled);
public sealed record ChatGptModel(string Slug, string DisplayName);

public sealed class ChatGptProviderService : IProviderService, IAccountProviderService
{
    const string Issuer = "https://auth.openai.com";
    const string Resource = "https://api.openai.com/v1";
    const string DirectScope = "chatgpt.tokens.use.direct";
    readonly HttpClient http;
    readonly IChatGptCredentialStore store;
    readonly SemaphoreSlim gate = new(1, 1);
    Vault? vault;
    readonly string applicationName;
    readonly Dictionary<string, CancellationTokenSource> accountLifetimes = new();
    long authenticationGeneration;
    public static ProviderDescriptor Descriptor => new("chatgpt", "ChatGPT", "chatgpt", "Continue with your ChatGPT account. Eligible plan usage and app limits apply.", [new("ChatGPT usage", "https://chatgpt.com/settings/usage")], SetupKind: ProviderSetupKind.Account, UsageUrl: "https://chatgpt.com/settings/usage");

    public ChatGptProviderService(HttpClient? http = null, IChatGptCredentialStore? store = null, string applicationName = "AI-front")
    {
        if (string.IsNullOrWhiteSpace(applicationName)) throw new ArgumentException("An application name is required.", nameof(applicationName));
        this.http = http ?? new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(3) };
        this.store = store ?? new NativeCredentialStore(applicationName);
        this.applicationName = applicationName;
    }

    /// <summary>Whether the default protected credential store supports this platform.</summary>
    public static bool IsSupported => Credentials.NativeCredentialStore.IsSupported;

    public ProviderPath ResolvePath(string providerId, string? savedPath = null) => new("", ExecutablePathStatus.Unavailable, "ChatGPT account sign-in");
    public async Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string providerId, CancellationToken cancellationToken = default)
    {
        if (providerId != "chatgpt") return [];
        await gate.WaitAsync(cancellationToken);
        try
        {
            await using var lease = await store.AcquireAsync(cancellationToken);
            await Load(cancellationToken);
            return vault!.Profiles.Select(p => new ProviderAccount(p.Id, (p.Email ?? "ChatGPT account") + " · " + p.Id[..6], p.AccessToken != null && HasPermission(p.Scope))).ToArray();
        }
        finally { gate.Release(); }
    }

    public async Task<ChatGptAccount?> GetAccountAsync(string accountId, CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            await using var lease = await store.AcquireAsync(cancellationToken);
            await Load(cancellationToken);
            var profile = vault!.Profiles.FirstOrDefault(p => p.Id == accountId);
            return profile?.Subject is { } subject ? new(profile.Id, subject, profile.Email, profile.ClientId ?? "", HasPermission(profile.Scope) && profile.AccessToken != null) : null;
        }
        finally { gate.Release(); }
    }
    public async Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => (await CheckSetupAsync(config, cancellationToken)).Readiness;
    public async Task<ProviderSetupResult> CheckSetupAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        if (config.ProviderId != "chatgpt") return new(SetupReadiness.Unavailable, "Choose a supported provider.");
        try
        {
            var account = config.ConnectionId == null ? null : await GetAccountAsync(config.ConnectionId, cancellationToken);
            if (account == null) return new(SetupReadiness.NeedsSetup, "Continue with ChatGPT to connect your account.");
            if (!account.PlanUsageEnabled) return new(SetupReadiness.NeedsSetup, "Sign-in succeeded, but ChatGPT plan usage was not granted. Continue with ChatGPT and allow plan usage.");
            await AccessToken(config.ConnectionId!, cancellationToken);
            return new(SetupReadiness.Ready, ConnectionId: config.ConnectionId);
        }
        catch (OperationCanceledException) { throw; }
        catch (ChatGptException error) { return new(SetupReadiness.NeedsSetup, error.Message, config.ConnectionId); }
        catch { return new(SetupReadiness.NeedsSetup, "Your ChatGPT session is unavailable. Continue with ChatGPT to reconnect."); }
    }

    public async Task<AccountSignInAttempt> BeginSignInAsync(string providerId = "chatgpt", string? accountId = null, CancellationToken cancellationToken = default)
    {
        if (providerId != "chatgpt") throw new ArgumentException("Unsupported account provider.", nameof(providerId));
        await gate.WaitAsync(cancellationToken);
        Registration previous;
        string hostId;
        try
        {
            await using var lease = await store.AcquireAsync(cancellationToken);
            await Load(cancellationToken);
            hostId = vault!.HostId;
            previous = accountId == null ? new(Guid.NewGuid().ToString("N")) : Profile(accountId) with { };
        }
        finally { gate.Release(); }
        var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start(4);
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var redirect = $"http://127.0.0.1:{port}/auth/callback";
        var state = Random();
        var nonce = Random();
        var verifier = Random();
        var generation = Interlocked.Increment(ref authenticationGeneration);
        var clientId = previous.ClientId ?? "dynamic_agent_client";
        var query = new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["ext_agent_host_id"] = hostId,
            ["response_type"] = "code",
            ["redirect_uri"] = redirect,
            ["scope"] = "openid profile email offline_access resource.invoke chatgpt.tokens.use.direct",
            ["resource"] = Resource,
            ["state"] = state,
            ["nonce"] = nonce,
            ["code_challenge_method"] = "S256",
            ["code_challenge"] = Encode(Hash(Encoding.ASCII.GetBytes(verifier)))
        };
        if (previous.ClientId == null) query["agent_name_hint"] = applicationName;
        else if (previous.IdToken != null) query["id_token_hint"] = previous.IdToken;
        if (previous.AccessToken != null && previous.IdToken != null && !HasPermission(previous.Scope))
            query["prompt"] = "consent";
        var url = Issuer + "/api/accounts/authorize?" + string.Join("&", query.Select(p => Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value)));
        var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        lifetime.CancelAfter(TimeSpan.FromMinutes(5));
        async Task<ProviderSetupResult> Complete()
        {
            try
            {
                var callback = await ReadCallback(listener, state, lifetime.Token);
                var issued = previous.ClientId ?? callback.GetValueOrDefault("client_id");
                if (string.IsNullOrWhiteSpace(issued) || issued == "dynamic_agent_client" || (callback.TryGetValue("client_id", out var returned) && returned != issued)) throw Failure();
                if (previous.ClientId == null)
                {
                    await gate.WaitAsync(lifetime.Token);
                    try
                    {
                        await using var lease = await store.AcquireAsync(lifetime.Token);
                        await Load(lifetime.Token);
                        if (generation != Interlocked.Read(ref authenticationGeneration)) throw Failure();
                        await SaveProfile(previous with { ClientId = issued }, lifetime.Token);
                        previous = Profile(previous.Id);
                    }
                    finally { gate.Release(); }
                }
                var token = await PostToken(new() { ["grant_type"] = "authorization_code", ["client_id"] = issued, ["code"] = callback.GetValueOrDefault("code") ?? throw Failure(), ["code_verifier"] = verifier, ["redirect_uri"] = redirect, ["resource"] = Resource }, lifetime.Token);
                var identity = await ValidateIdToken(token.IdToken ?? throw Failure(), issued, nonce, lifetime.Token, receivedAt: token.ReceivedAt);
                if (previous.Subject != null && identity.Subject != previous.Subject) throw Failure();
                var updated = previous with { ClientId = issued, Subject = identity.Subject, Email = identity.Email, AccessToken = token.AccessToken, RefreshToken = token.RefreshToken, IdToken = token.IdToken, PendingIdToken = null, PendingIdentityReceivedAt = null, Scope = token.Scope ?? "", Expires = token.ReceivedAt.AddSeconds(token.ExpiresIn), EarliestRefresh = token.EarliestRefresh, Nonce = nonce };
                await gate.WaitAsync(lifetime.Token);
                try
                {
                    await using var lease = await store.AcquireAsync(lifetime.Token);
                    await Load(lifetime.Token);
                    lifetime.Token.ThrowIfCancellationRequested();
                    if (previous.ClientId != null && Profile(previous.Id).Revision != previous.Revision) throw Failure();
                    if (generation != Interlocked.Read(ref authenticationGeneration)) throw Failure();
                    await SaveProfile(updated, lifetime.Token);
                    EndAccountWork(previous.Id);
                }
                finally { gate.Release(); }
                return HasPermission(updated.Scope) ? new(SetupReadiness.Ready, ConnectionId: updated.Id) : new(SetupReadiness.NeedsSetup, "Sign-in succeeded, but permission to use your ChatGPT plan was not granted.", updated.Id);
            }
            catch (OperationCanceledException) { return new(SetupReadiness.NeedsSetup, "ChatGPT sign-in was cancelled or timed out. Try again."); }
            catch (ChatGptException error) { return new(SetupReadiness.NeedsSetup, error.Message, previous.ClientId == null ? null : previous.Id); }
            catch { return new(SetupReadiness.NeedsSetup, "ChatGPT sign-in could not be verified. Try again.", previous.ClientId == null ? null : previous.Id); }
            finally { listener.Stop(); lifetime.Dispose(); }
        }
        var completion = Complete();
        return new(url, completion, () => { try { lifetime.Cancel(); } catch (ObjectDisposedException) { } });
    }

    public async Task<ProviderDisconnectResult> DisconnectAsync(string providerId = "chatgpt", string? accountId = null, CancellationToken cancellationToken = default)
    {
        if (providerId != "chatgpt") throw new ArgumentException("Unsupported account provider.", nameof(providerId));
        Interlocked.Increment(ref authenticationGeneration);
        await gate.WaitAsync(cancellationToken);
        var revoked = true;
        try
        {
            await using var lease = await store.AcquireAsync(cancellationToken);
            await Load(cancellationToken);
            if (accountId == null) return new();
            var registration = Profile(accountId);
            EndAccountWork(accountId);
            if (registration.RefreshToken != null)
            {
                try
                {
                    var discovery = await Json(Issuer + "/.well-known/openid-configuration", cancellationToken);
                    var endpoint = discovery.GetProperty("revocation_endpoint").GetString()!;
                    if (!endpoint.StartsWith(Issuer + "/", StringComparison.Ordinal)) throw Failure();
                    revoked = await Revoke(endpoint, registration, cancellationToken);
                }
                catch { revoked = false; }
            }
            await SaveProfile(registration with { AccessToken = null, RefreshToken = null, IdToken = null, PendingIdToken = null, PendingIdentityReceivedAt = null, Scope = "", Expires = default }, CancellationToken.None);
        }
        finally { gate.Release(); }
        return new(revoked ? null : "Signed out locally. Remote revocation was not confirmed; disconnect this app in ChatGPT Settings.");
    }

    async Task<bool> Revoke(string endpoint, Registration registration, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (attempt > 0) await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), ct);
            try
            {
                using var response = await http.PostAsync(endpoint, new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["token"] = registration.RefreshToken!,
                    ["token_type_hint"] = "refresh_token",
                    ["client_id"] = registration.ClientId!
                }), ct);
                if (response.StatusCode == HttpStatusCode.OK) return true;
                if ((int)response.StatusCode < 500) return false;
            }
            catch (HttpRequestException) when (attempt < 2) { }
        }
        return false;
    }

    public async Task<IReadOnlyList<ChatGptModel>> GetModelsAsync(string accountId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Resource + "/models");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await AccessToken(accountId, cancellationToken));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode) throw await ChatGptException.FromResponse(response, cancellationToken);
        var root = await ReadJson(response, cancellationToken);
        return root.GetProperty("models").EnumerateArray().Where(m => m.GetProperty("visibility").GetString() == "list").Take(256).Select(m => new ChatGptModel(m.GetProperty("slug").GetString()!, m.GetProperty("display_name").GetString()!)).ToArray();
    }
    public IChatSession CreateSession(ProviderConfig config)
    {
        if (config.ProviderId != "chatgpt" || config.ConnectionId == null) throw new ArgumentException("Choose a connected ChatGPT account.", nameof(config));
        return new ChatGptSession(this, http, config.ConnectionId);
    }

    internal CancellationToken AccountCancellation(string id)
    {
        lock (accountLifetimes)
        {
            if (!accountLifetimes.TryGetValue(id, out var lifetime)) accountLifetimes[id] = lifetime = new();
            return lifetime.Token;
        }
    }

    void EndAccountWork(string id)
    {
        lock (accountLifetimes)
        {
            if (accountLifetimes.Remove(id, out var lifetime)) lifetime.Cancel();
        }
    }

    internal async Task<string> AccessToken(string accountId, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            await using var lease = await store.AcquireAsync(ct);
            await Load(ct);
            var registration = Profile(accountId);
            if (!HasPermission(registration.Scope) || registration.AccessToken == null) throw Failure();
            if (registration.Nonce == null && registration.IdToken != null)
            {
                var originalClaims = JsonSerializer.Deserialize<JsonElement>(Decode(registration.IdToken.Split('.')[1]));
                registration = registration with { Nonce = String(originalClaims, "nonce") };
            }
            if (registration.PendingIdToken != null)
                registration = await VerifyRefreshedIdentity(registration, ct);
            var now = DateTimeOffset.UtcNow;
            if (registration.Expires <= now.AddMinutes(1) && registration.EarliestRefresh <= now)
            {
                ct.ThrowIfCancellationRequested();
                // Once refresh starts, caller cancellation must not lose a server-rotated token.
                using var refresh = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                Token token;
                try
                {
                    token = await PostToken(new() { ["grant_type"] = "refresh_token", ["client_id"] = registration.ClientId!, ["refresh_token"] = registration.RefreshToken ?? throw Failure(), ["resource"] = Resource }, refresh.Token);
                }
                catch (ChatGptException error) when (error.UnusableRefreshToken)
                {
                    await SaveProfile(registration with { AccessToken = null, RefreshToken = null, IdToken = null, PendingIdToken = null, PendingIdentityReceivedAt = null, Scope = "" }, CancellationToken.None);
                    throw;
                }
                var scope = token.Scope ?? registration.Scope;
                registration = registration with { AccessToken = token.AccessToken, RefreshToken = token.RefreshToken ?? registration.RefreshToken, Scope = scope, Expires = token.ReceivedAt.AddSeconds(token.ExpiresIn), EarliestRefresh = token.EarliestRefresh, PendingIdToken = token.IdToken, PendingIdentityReceivedAt = token.IdToken == null ? null : token.ReceivedAt };
                await SaveProfile(registration, CancellationToken.None);
                ct.ThrowIfCancellationRequested();
                if (registration.PendingIdToken != null)
                    registration = await VerifyRefreshedIdentity(registration, ct);
                if (!HasPermission(scope)) throw Failure();
            }
            if (registration.Expires <= DateTimeOffset.UtcNow)
                throw new ChatGptException("ChatGPT session renewal is not available yet. Retry later.");
            return Profile(accountId).AccessToken!;
        }
        finally { gate.Release(); }
    }
    async Task<Registration> VerifyRefreshedIdentity(Registration registration, CancellationToken ct)
    {
        ChatGptAccount identity;
        try
        {
            identity = await ValidateIdToken(registration.PendingIdToken!, registration.ClientId!, registration.Nonce, ct, requireNonce: false, receivedAt: registration.PendingIdentityReceivedAt);
            if (identity.Subject != registration.Subject) throw Failure();
        }
        catch (Exception error) when (error is InvalidOperationException or JsonException or FormatException or SecurityTokenException)
        {
            await SaveProfile(registration with { AccessToken = null, RefreshToken = null, IdToken = null, PendingIdToken = null, PendingIdentityReceivedAt = null, Scope = "" }, CancellationToken.None);
            throw;
        }
        var updated = registration with { IdToken = registration.PendingIdToken, PendingIdToken = null, PendingIdentityReceivedAt = null, Email = identity.Email ?? registration.Email };
        await SaveProfile(updated, CancellationToken.None);
        return updated;
    }

    async Task Load(CancellationToken ct)
    {
        var value = await store.ReadAsync(ct);
        if (value?.Length > 4_194_304) throw Failure();
        vault = value == null ? new("urn:uuid:" + Guid.NewGuid(), []) : JsonSerializer.Deserialize<Vault>(value) ?? throw Failure();
        if (value == null) await store.WriteAsync(JsonSerializer.Serialize(vault), ct);
    }

    Registration Profile(string id) => vault!.Profiles.SingleOrDefault(p => p.Id == id) ?? throw Failure();

    async Task SaveProfile(Registration value, CancellationToken ct)
    {
        value = value with { Revision = Guid.NewGuid().ToString("N") };
        var profiles = vault!.Profiles.ToList();
        var index = profiles.FindIndex(p => p.Id == value.Id);
        if (index >= 0) profiles[index] = value;
        else profiles.Add(value);
        var updated = vault with { Profiles = profiles };
        await store.WriteAsync(JsonSerializer.Serialize(updated), ct);
        vault = updated;
    }
    async Task<Token> PostToken(Dictionary<string, string> form, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Issuer + "/api/accounts/oauth/token") { Content = new FormUrlEncodedContent(form) };
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) throw await ChatGptException.FromResponse(response, ct);
        var root = await ReadJson(response, ct);
        var receivedAt = DateTimeOffset.UtcNow;
        if (root.GetProperty("token_type").GetString()?.Equals("Bearer", StringComparison.OrdinalIgnoreCase) != true) throw Failure();
        var expiry = root.GetProperty("expires_in").GetInt32();
        if (expiry <= 0) throw Failure();
        var accessToken = root.GetProperty("access_token").GetString();
        if (string.IsNullOrWhiteSpace(accessToken)) throw Failure();
        var earliest = root.TryGetProperty("earliest_refresh_at", out var value) && value.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeSeconds(value.GetInt64()) : default;
        return new(accessToken, String(root, "refresh_token"), String(root, "id_token"), String(root, "scope"), expiry, earliest, receivedAt);
    }
    async Task<ChatGptAccount> ValidateIdToken(string jwt, string client, string? nonce, CancellationToken ct, bool requireNonce = true, DateTimeOffset? receivedAt = null)
    {
        if (jwt.Length > 65536) throw Failure();
        var parts = jwt.Split('.');
        if (parts.Length != 3) throw Failure();
        var header = JsonSerializer.Deserialize<JsonElement>(Decode(parts[0]));
        var claims = JsonSerializer.Deserialize<JsonElement>(Decode(parts[1]));
        if (header.EnumerateObject().GroupBy(p => p.Name).Any(g => g.Count() != 1) || claims.EnumerateObject().GroupBy(p => p.Name).Any(g => g.Count() != 1)) throw Failure();
        IEnumerable<SecurityKey> keys;
        try { keys = new JsonWebKeySet((await Json(Issuer + "/.well-known/jwks.json", ct)).GetRawText()).GetSigningKeys(); }
        catch (OperationCanceledException) { throw; }
        catch (ChatGptException) { throw; }
        catch { throw new ChatGptException("ChatGPT identity verification is temporarily unavailable. Retry later; your connection is saved."); }
        var validationTime = (receivedAt ?? DateTimeOffset.UtcNow).UtcDateTime;
        var handler = new JsonWebTokenHandler { MaximumTokenSizeInBytes = 65536 };
        var validation = await handler.ValidateTokenAsync(jwt, new TokenValidationParameters
        {
            ValidIssuer = Issuer,
            ValidAudience = client,
            IssuerSigningKeys = keys,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            TryAllIssuerSigningKeys = false,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            // The protected checkpoint records local receipt time, never a provider-controlled claim.
            LifetimeValidator = (notBefore, expires, _, _) => expires.HasValue && expires.Value > validationTime
                && (!notBefore.HasValue || (notBefore.Value <= validationTime && notBefore.Value <= expires.Value)),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero
        });
        var returnedNonce = String(claims, "nonce");
        if (!validation.IsValid || (nonce != null && (requireNonce || returnedNonce != null) && returnedNonce != nonce)) throw Failure();
        var audiences = claims.GetProperty("aud");
        if (audiences.ValueKind == JsonValueKind.Array && audiences.GetArrayLength() > 1 && String(claims, "azp") != client) throw Failure();
        if (claims.TryGetProperty("azp", out var azp) && azp.GetString() != client) throw Failure();
        if (claims.TryGetProperty("iat", out var issuedAt) && issuedAt.GetInt64() > new DateTimeOffset(validationTime).AddMinutes(1).ToUnixTimeSeconds()) throw Failure();
        var subject = String(claims, "sub");
        if (string.IsNullOrWhiteSpace(subject)) throw Failure();
        return new("", subject, String(claims, "email"), client, true);
    }
    async Task<JsonElement> Json(string url, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) throw await ChatGptException.FromResponse(response, ct);
        return await ReadJson(response, ct);
    }
    internal static async Task<JsonElement> ReadJson(HttpResponseMessage response, CancellationToken ct)
    {
        using var stream = await ReadStream(response.Content, ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        while (true)
        {
            var count = await stream.ReadAsync(chunk, ct);
            if (count == 0) break;
            if (buffer.Length + count > 1_048_576) throw Failure();
            buffer.Write(chunk, 0, count);
        }
        return JsonSerializer.Deserialize<JsonElement>(buffer.ToArray());
    }
    static async Task<Dictionary<string, string>> ReadCallback(System.Net.Sockets.TcpListener listener, string state, CancellationToken ct)
    {
        while (true)
        {
            using var client = await AcceptClient(listener, ct);
            using var connection = CancellationTokenSource.CreateLinkedTokenSource(ct);
            connection.CancelAfter(TimeSpan.FromSeconds(5));
            using var stream = client.GetStream();
            Dictionary<string, string>? query = null;
            try
            {
                var bytes = new List<byte>();
                var next = new byte[1];
                while (bytes.Count < 16384)
                {
                    if (await stream.ReadAsync(next, connection.Token) == 0) break;
                    bytes.Add(next[0]);
                    if (bytes.Count >= 4 && bytes[^4] == 13 && bytes[^3] == 10 && bytes[^2] == 13 && bytes[^1] == 10) break;
                }
                var headers = Encoding.ASCII.GetString(bytes.ToArray()).Split("\r\n");
                var pieces = headers[0].Split(' ');
                if (bytes.Count >= 16384 || pieces.Length != 3 || pieces[0] != "GET" || !pieces[1].StartsWith("/auth/callback?", StringComparison.Ordinal) || headers.Any(h => h.StartsWith("Origin:", StringComparison.OrdinalIgnoreCase))) throw Failure();
                query = new Uri("http://127.0.0.1" + pieces[1]).Query[1..].Split('&').Select(p => p.Split('=', 2)).ToDictionary(p => Uri.UnescapeDataString(p[0]), p => p.Length > 1 ? Uri.UnescapeDataString(p[1]) : "");
                if (query.GetValueOrDefault("state") != state) query = null;
                var body = query != null ? "ChatGPT sign-in received. Return to AI-front." : "Sign-in could not be verified. Return to AI-front and try again.";
                var response = Encoding.UTF8.GetBytes($"HTTP/1.1 {(query != null ? "200 OK" : "400 Bad Request")}\r\nContent-Type: text/plain; charset=utf-8\r\nCache-Control: no-store\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}");
                await stream.WriteAsync(response, connection.Token);
            }
            catch (Exception) when (!ct.IsCancellationRequested) { continue; }
            if (query == null) continue;
            if (query.ContainsKey("error")) throw Failure();
            return query;
        }
    }
    static bool HasPermission(string scope) => scope.Split(' ').Contains(DirectScope);
    static string Random()
    {
        var bytes = new byte[32];
        using var random = RandomNumberGenerator.Create();
        random.GetBytes(bytes);
        return Encode(bytes);
    }
    static byte[] Hash(byte[] bytes) { using var hash = SHA256.Create(); return hash.ComputeHash(bytes); }

    internal static async Task<Stream> ReadStream(HttpContent content, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
#if NETSTANDARD2_1
        return await content.ReadAsStreamAsync();
#else
        return await content.ReadAsStreamAsync(ct);
#endif
    }

    static async Task<System.Net.Sockets.TcpClient> AcceptClient(System.Net.Sockets.TcpListener listener, CancellationToken ct)
    {
        using var cancelled = ct.Register(listener.Stop);
        try { return await listener.AcceptTcpClientAsync(); }
        catch (Exception) when (ct.IsCancellationRequested) { throw new OperationCanceledException(ct); }
    }
    internal static string Encode(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    internal static byte[] Decode(string value) => Convert.FromBase64String(value.Replace('-', '+').Replace('_', '/') + new string('=', (4 - value.Length % 4) % 4));
    internal static string? String(JsonElement value, string name) => value.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    static InvalidOperationException Failure() => new("ChatGPT authorization could not be verified. Sign in again.");
    sealed record Vault(string HostId, List<Registration> Profiles);
    sealed record Registration(string Id, string? ClientId = null, string? Subject = null, string? Email = null, string? AccessToken = null, string? RefreshToken = null, string? IdToken = null, string Scope = "", DateTimeOffset Expires = default, string Revision = "", DateTimeOffset EarliestRefresh = default, string? Nonce = null, string? PendingIdToken = null, DateTimeOffset? PendingIdentityReceivedAt = null);
    sealed record Token(string AccessToken, string? RefreshToken, string? IdToken, string? Scope, int ExpiresIn, DateTimeOffset EarliestRefresh, DateTimeOffset ReceivedAt);
}
