using AIFront.Core;
using AIFront.Providers.ChatGpt;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if (args.Contains("--native-store-test"))
{
    var native = new NativeCredentialStore("AI-front.synthetic." + Guid.NewGuid());
    try
    {
        var value = new string('x', 16000);
        await native.WriteAsync(value);
        if (await native.ReadAsync() != value) throw new Exception("Native credential roundtrip failed.");
        await native.WriteAsync(value + "replacement");
        if (await native.ReadAsync() != value + "replacement") throw new Exception("Native credential overwrite failed.");
        await native.DeleteAsync();
        if (await native.ReadAsync() != null) throw new Exception("Native credential deletion failed.");
        Console.WriteLine("PASS isolated native credential roundtrip, overwrite and deletion (>12KiB).");
    }
    finally { await native.DeleteAsync(); }
    return;
}

await Run("registration, PKCE, catalog, streaming and signout", async () =>
{
    var fixture = new Fixture();
    var provider = fixture.Provider;
    var first = await provider.BeginSignInAsync();
    var query = Query(first.AuthorizationUrl);
    Assert(query["client_id"] == "dynamic_agent_client" && query["agent_name_hint"] == "AI-front", "dynamic registration");
    Assert(query["ext_agent_host_id"].StartsWith("urn:uuid:") && query["code_challenge_method"] == "S256", "host/PKCE");
    fixture.Nonce = query["nonce"];
    fixture.ExpectedChallenge = query["code_challenge"];
    fixture.ExpectedRedirect = query["redirect_uri"];
    await Callback(query, "state=wrong&code=hostile&client_id=wrong");
    Assert(!first.Completion.IsCompleted && fixture.TokenCalls == 0, "hostile callback ignored");
    await Callback(query, "state=" + query["state"] + "&code=valid-code&client_id=oaiapp_fixture");
    var connected = await first.Completion;
    Assert(connected.Readiness == SetupReadiness.Ready && connected.ConnectionId != null, "verified registration");
    var connection = connected.ConnectionId!;
    var models = await provider.GetModelsAsync(connection);
    Assert(models.Count == 2 && models[0].Slug == "remote-first", "server catalog ordering/filtering");
    var events = new List<ChatEvent>();
    await provider.CreateSession(new("chatgpt", "", connection)).SendAsync("request", new("hello", new("{}"), []), events.Add);
    Assert(events.Select(e => e.Kind).SequenceEqual(new[] { "delta", "completed" }), "terminal completion");
    Assert(fixture.LastRequest.GetProperty("model").GetString() == "remote-first", "dynamic model");
    Assert(!fixture.LastRequest.GetProperty("store").GetBoolean() && fixture.LastRequest.GetProperty("stream").GetBoolean(), "public stream constraints");
    await provider.DisconnectAsync("chatgpt", connection);
    Assert(fixture.Revoked && !(fixture.Store.Value ?? "").Contains("access-secret"), "revocation clears tokens");
    var returning = await provider.BeginSignInAsync("chatgpt", connection);
    var returningQuery = Query(returning.AuthorizationUrl);
    Assert(returningQuery["client_id"] == "oaiapp_fixture" && returningQuery["ext_agent_host_id"] == query["ext_agent_host_id"] && !returningQuery.ContainsKey("id_token_hint") && !returningQuery.ContainsKey("prompt"), "retained registration without signed-out hint or forced consent");
    returning.Cancel();
    await returning.Completion;
});

foreach (var mutation in new[] { "signature", "nonce", "issuer", "audience", "expired", "missing-client", "scope", "algorithm", "key", "not-before", "issued-in-future", "authorized-party", "duplicate-claim" })
    await Run("reject or disable " + mutation, async () =>
    {
        var fixture = new Fixture { Mutation = mutation };
        var attempt = await fixture.Provider.BeginSignInAsync();
        var query = Query(attempt.AuthorizationUrl);
        fixture.Nonce = query["nonce"];
        await Callback(query, "state=" + query["state"] + "&code=valid" + (mutation == "missing-client" ? "" : "&client_id=oaiapp_fixture"));
        Assert((await attempt.Completion).Readiness != SetupReadiness.Ready, "untrusted sign-in must not authorize inference");
        Assert((await fixture.Provider.CheckSetupAsync(new("chatgpt", ""))).Readiness != SetupReadiness.Ready, "saved state must not authorize inference");
    });

await Run("declined plan usage requests consent on explicit reconnect", async () =>
{
    var fixture = new Fixture { Mutation = "scope" };
    var attempt = await fixture.Provider.BeginSignInAsync();
    var initial = Query(attempt.AuthorizationUrl);
    fixture.Nonce = initial["nonce"];
    await Callback(initial, "state=" + initial["state"] + "&code=valid&client_id=oaiapp_fixture");
    var result = await attempt.Completion;
    Assert(result.Readiness == SetupReadiness.NeedsSetup && result.ConnectionId != null, "identity retained without inference permission");
    var reconnect = await fixture.Provider.BeginSignInAsync("chatgpt", result.ConnectionId);
    var returning = Query(reconnect.AuthorizationUrl);
    Assert(returning["client_id"] == "oaiapp_fixture" && returning["ext_agent_host_id"] == initial["ext_agent_host_id"], "declined registration and host reused");
    Assert(returning.GetValueOrDefault("prompt") == "consent" && returning["scope"] == initial["scope"] && returning.ContainsKey("id_token_hint"), "explicit re-enable requests full-scope consent");
    reconnect.Cancel();
    await reconnect.Completion;
    Assert(fixture.TokenCalls == 1 && fixture.ResponseCalls == 0, "reconnect URL does not call provider or infer");
});

await Run("cancelled and stale attempts preserve active registration", async () =>
{
    var fixture = new Fixture();
    var attempt = await fixture.Provider.BeginSignInAsync();
    attempt.Cancel();
    Assert((await attempt.Completion).Readiness != SetupReadiness.Ready && fixture.TokenCalls == 0, "cancelled sign-in");
    var stale = await fixture.Provider.BeginSignInAsync();
    var staleQuery = Query(stale.AuthorizationUrl);
    var current = await fixture.Provider.BeginSignInAsync();
    fixture.Nonce = staleQuery["nonce"];
    await Callback(staleQuery, "state=" + staleQuery["state"] + "&code=valid&client_id=oaiapp_fixture");
    Assert((await stale.Completion).Readiness != SetupReadiness.Ready, "stale attempt rejected");
    current.Cancel();
    await current.Completion;
});

await Run("incomplete streams fail after partial text", async () =>
{
    var fixture = new Fixture { Stream = "data: {\"type\":\"response.output_text.delta\",\"delta\":\"partial\"}\n\n" };
    await fixture.SignIn();
    var events = new List<ChatEvent>();
    await fixture.Provider.CreateSession(new("chatgpt", "", fixture.ConnectionId)).SendAsync("request", new("hello", new("{}"), []), events.Add);
    Assert(events.Last().Kind == "error" && events.Last().ErrorCode == ChatErrorCode.ResponseIncomplete && events.All(e => e.Kind != "completed"), "interrupted stream not success");
});
await Run("rotating refresh is serialized across service instances", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    var root = System.Text.Json.Nodes.JsonNode.Parse(fixture.Store.Value!)!;
    root["Profiles"]![0]!["Expires"] = DateTimeOffset.UtcNow.AddMinutes(-1).ToString("O");
    fixture.Store.Value = root.ToJsonString();
    var another = new ChatGptProviderService(new HttpClient(fixture), fixture.Store);
    await Task.WhenAll(fixture.Provider.GetModelsAsync(fixture.ConnectionId!), another.GetModelsAsync(fixture.ConnectionId!));
    Assert(fixture.RefreshCalls == 1 && fixture.Store.Value.Contains("refresh-rotated"), "one refresh with replacement token persisted");
    await another.DisconnectAsync("chatgpt", fixture.ConnectionId);
    Assert((await fixture.Provider.CheckSetupAsync(new("chatgpt", "", fixture.ConnectionId))).Readiness != SetupReadiness.Ready, "stale service cannot use disconnected credentials");
});

await Run("cancelled refresh persists rotation before returning", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    var root = System.Text.Json.Nodes.JsonNode.Parse(fixture.Store.Value!)!;
    root["Profiles"]![0]!["Expires"] = DateTimeOffset.UtcNow.AddMinutes(-1).ToString("O");
    fixture.Store.Value = root.ToJsonString();
    using var cancellation = new CancellationTokenSource();
    fixture.AfterRefresh = cancellation.Cancel;
    try { await fixture.Provider.GetModelsAsync(fixture.ConnectionId!, cancellation.Token); }
    catch (OperationCanceledException) { }
    Assert(fixture.Store.Value.Contains("refresh-rotated"), "replacement refresh token survives caller cancellation");
});

await Run("explicit empty refreshed scope disables plan usage", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    fixture.Expire();
    fixture.RefreshScope = "";
    var events = new List<ChatEvent>();
    await fixture.Provider.CreateSession(new("chatgpt", "", fixture.ConnectionId)).SendAsync("request", new("hello", new("{}"), []), events.Add);
    Assert(events.Last().Kind == "error" && fixture.ModelCalls == 0 && fixture.ResponseCalls == 0, "removed grant blocks model and inference calls");
    var restarted = new ChatGptProviderService(new HttpClient(fixture), fixture.Store);
    var account = await restarted.GetAccountAsync(fixture.ConnectionId!);
    Assert(account != null && !account.PlanUsageEnabled && fixture.Store.Value!.Contains("refresh-rotated"), "disabled grant and rotation persist across restart");
});

await Run("refreshed identity is retained and cancellation resumes verification", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    fixture.Expire();
    fixture.RefreshIdentity = true;
    using var cancellation = new CancellationTokenSource();
    fixture.AfterRefresh = cancellation.Cancel;
    try { await fixture.Provider.GetModelsAsync(fixture.ConnectionId!, cancellation.Token); }
    catch (OperationCanceledException) { }
    Assert(fixture.Store.Value!.Contains("refresh-rotated"), "rotation checkpoint retained");
    var restarted = new ChatGptProviderService(new HttpClient(fixture), fixture.Store);
    await restarted.GetModelsAsync(fixture.ConnectionId!);
    var returning = await restarted.BeginSignInAsync("chatgpt", fixture.ConnectionId);
    Assert(Query(returning.AuthorizationUrl)["id_token_hint"] == fixture.LastRefreshIdentity && !Query(returning.AuthorizationUrl).ContainsKey("prompt"), "granted account retains hint without forced consent");
    Assert(fixture.RefreshCalls == 1, "restart uses checkpoint without rotating twice");
    returning.Cancel();
    await returning.Completion;
});

foreach (var malformedKeys in new[] { false, true })
await Run("identity verification outage preserves rotation for restart", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    fixture.Expire();
    fixture.RefreshIdentity = true;
    fixture.FailKeys = true;
    fixture.MalformedKeys = malformedKeys;
    try { await fixture.Provider.GetModelsAsync(fixture.ConnectionId!); throw new Exception("expected JWKS failure"); }
    catch (ChatGptException) { }
    Assert(fixture.Store.Value!.Contains("refresh-rotated") && fixture.ModelCalls == 0, "pending identity cannot reach models");
    fixture.FailKeys = false;
    var restarted = new ChatGptProviderService(new HttpClient(fixture), fixture.Store);
    await restarted.GetModelsAsync(fixture.ConnectionId!);
    Assert(fixture.RefreshCalls == 1 && fixture.ModelCalls == 1, "verification resumes without token reuse");
});

foreach (var expireAccess in new[] { false, true })
await Run("aged pending identity resumes at receipt time", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    fixture.Expire();
    fixture.RefreshIdentity = true;
    fixture.RefreshIdentityLifetimeSeconds = 2;
    fixture.FailKeys = true;
    try { await fixture.Provider.GetModelsAsync(fixture.ConnectionId!); throw new Exception("expected JWKS outage"); }
    catch (ChatGptException) { }
    await Task.Delay(3100);
    fixture.FailKeys = false;
    fixture.RefreshIdentityLifetimeSeconds = 3600;
    if (expireAccess) fixture.Expire();
    var restarted = new ChatGptProviderService(new HttpClient(fixture), fixture.Store);
    await restarted.GetModelsAsync(fixture.ConnectionId!);
    Assert(fixture.RefreshCalls == (expireAccess ? 2 : 1) && fixture.ModelCalls == 1, "aged checkpoint verifies without losing replacement and renews expired successor");
});

await Run("refreshed identity may omit authorization nonce", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    fixture.Expire();
    fixture.RefreshIdentity = true;
    fixture.Mutation = "omit-nonce";
    await fixture.Provider.GetModelsAsync(fixture.ConnectionId!);
    Assert(fixture.RefreshCalls == 1 && fixture.ModelCalls == 1, "refresh verifies signature and identity without requiring a new nonce");
});

foreach (var mutation in new[] { "subject", "nonce", "audience", "signature", "expired", "not-before", "issued-in-future", "missing-expiry" })
    await Run("refresh rejects changed " + mutation, async () =>
    {
        var fixture = new Fixture();
        await fixture.SignIn();
        fixture.Expire();
        fixture.RefreshIdentity = true;
        fixture.Mutation = mutation;
        try { await fixture.Provider.GetModelsAsync(fixture.ConnectionId!); throw new Exception("expected identity failure"); }
        catch (InvalidOperationException) { }
        Assert(fixture.ModelCalls == 0 && !fixture.Store.Value!.Contains("access-secret") && !fixture.Store.Value.Contains("refresh-rotated"), "untrusted refreshed credentials disabled");
        Assert(fixture.Store.Value!.Contains("oaiapp_fixture"), "registration survives identity failure");
    });

await Run("legacy saved identity retains nonce binding on refresh", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    fixture.Expire();
    var root = System.Text.Json.Nodes.JsonNode.Parse(fixture.Store.Value!)!;
    root["Profiles"]![0]!.AsObject().Remove("Nonce");
    fixture.Store.Value = root.ToJsonString();
    fixture.RefreshIdentity = true;
    fixture.Mutation = "nonce";
    try { await fixture.Provider.GetModelsAsync(fixture.ConnectionId!); throw new Exception("expected legacy nonce rejection"); }
    catch (InvalidOperationException) { }
    Assert(fixture.ModelCalls == 0 && !fixture.Store.Value!.Contains("refresh-rotated"), "legacy token nonce still binds refreshed identity");
});

await Run("refresh honors earliest time without using expired access", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    fixture.Expire();
    fixture.RefreshEarliest = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds();
    await fixture.Provider.GetModelsAsync(fixture.ConnectionId!);
    fixture.Expire(30);
    await fixture.Provider.GetModelsAsync(fixture.ConnectionId!);
    Assert(fixture.RefreshCalls == 1, "early refresh suppressed while access remains valid");
    fixture.Expire();
    try { await fixture.Provider.GetModelsAsync(fixture.ConnectionId!); throw new Exception("expected waiting for renewal"); }
    catch (ChatGptException) { }
    Assert(fixture.RefreshCalls == 1 && fixture.ModelCalls == 2, "expired access never reaches provider before earliest refresh");
});

foreach (var code in new[] { "subscription_sharing_user_unavailable", "invalid_client", "invalid_grant" })
    await Run("refresh recovery " + code, async () =>
    {
        var fixture = new Fixture();
        await fixture.SignIn();
        fixture.Expire();
        fixture.RefreshError = code;
        var before = fixture.Store.Value;
        try { await fixture.Provider.GetModelsAsync(fixture.ConnectionId!); throw new Exception("expected refresh failure"); }
        catch (ChatGptException error) { Assert(error.Code == code && !error.Message.Contains("secret diagnostic"), "typed safe error"); }
        Assert(fixture.ModelCalls == 0 && fixture.RefreshCalls == 1, "one refresh and zero inference");
        Assert(code == "invalid_grant" ? !fixture.Store.Value!.Contains("refresh-secret") : fixture.Store.Value == before, "only terminal refresh failure clears credentials");
    });

foreach (var code in new[] { "subscription_sharing_user_not_eligible", "subscription_sharing_usage_limit_exceeded", "subscription_sharing_usage_unavailable", "subscription_sharing_unsupported_capability", "subscription_sharing_route_not_supported", "chatpass_v2_scope_not_authorized" })
    await Run("structured inference recovery " + code, async () =>
    {
        var fixture = new Fixture();
        await fixture.SignIn();
        fixture.ResponseError = code;
        var before = fixture.Store.Value;
        var events = new List<ChatEvent>();
        await fixture.Provider.CreateSession(new("chatgpt", "", fixture.ConnectionId)).SendAsync("request", new("hello", new("{}"), []), events.Add);
        Assert(events.Count == 1 && events[0].Kind == "error" && !events[0].Text.Contains("secret diagnostic"), "safe HTTP error reaches chat");
        Assert(fixture.ResponseCalls == 1 && fixture.Store.Value == before, "no inference retry or credential removal");
        var expected = code switch
        {
            "subscription_sharing_user_not_eligible" => "eligibility",
            "subscription_sharing_usage_limit_exceeded" => "app limits",
            "subscription_sharing_usage_unavailable" => "temporarily unavailable",
            "subscription_sharing_unsupported_capability" => "not supported",
            _ => "configuration"
        };
        Assert(events[0].Text.Contains(expected), "distinct recovery action");
        var expectedCode = code switch
        {
            "subscription_sharing_user_not_eligible" => ChatErrorCode.ModelAccessDenied,
            "subscription_sharing_usage_limit_exceeded" => ChatErrorCode.RateLimited,
            "subscription_sharing_usage_unavailable" => ChatErrorCode.ProviderUnavailable,
            _ => ChatErrorCode.InvalidRequest
        };
        Assert(events[0].ErrorCode == expectedCode, "typed recovery reaches shared frontend");
    });

await Run("models preserve safe typed HTTP identifiers", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    fixture.ModelError = true;
    try { await fixture.Provider.GetModelsAsync(fixture.ConnectionId!); throw new Exception("expected model denial"); }
    catch (ChatGptException error)
    {
        Assert(error.BodyKind == ChatGptErrorBodyKind.ErrorObject && error.StatusCode == HttpStatusCode.Forbidden && error.Code == "subscription_sharing_unsupported_capability" && error.Parameter == "model" && error.RequestId == "req_fixture", "typed transport boundary");
    }
});

await Run("account registrations remain isolated and can be added", async () =>
{
    var fixture = new Fixture();
    await fixture.SignIn();
    var first = fixture.ConnectionId!;
    var adding = await fixture.Provider.BeginSignInAsync();
    var query = Query(adding.AuthorizationUrl);
    Assert(query["client_id"] == "dynamic_agent_client" && !query.ContainsKey("id_token_hint"), "add uses clean dynamic registration");
    fixture.Nonce = query["nonce"];
    await Callback(query, "state=" + query["state"] + "&code=valid&client_id=oaiapp_fixture");
    var second = (await adding.Completion).ConnectionId!;
    Assert(second != first && (await fixture.Provider.ListAccountsAsync("chatgpt")).Count == 2, "distinct opaque profile references");
    await fixture.Provider.DisconnectAsync("chatgpt", second);
    Assert((await fixture.Provider.CheckSetupAsync(new("chatgpt", "", first))).Readiness == SetupReadiness.Ready, "disconnect does not erase other profile");
    var returning = await fixture.Provider.BeginSignInAsync("chatgpt", second);
    Assert(Query(returning.AuthorizationUrl)["client_id"] == "oaiapp_fixture", "disconnected issued registration reused");
    returning.Cancel();
    await returning.Completion;
});

foreach (var stream in new[]
{
    "data: {\"type\":\"response.refusal.delta\",\"delta\":\"Cannot help\"}\n\ndata: {\"type\":\"response.completed\"}\n\n",
    "data: {\"type\":\"response.failed\",\"response\":{\"error\":{\"code\":\"subscription_sharing_usage_limit_exceeded\",\"message\":\"secret diagnostic\"}}}\n\n",
    "data: {\"type\":\"response.completed\",\"response\":{\"status\":\"incomplete\"}}\n\n",
    "data: " + new string('x', 300000),
    "data: {\"type\":\"response.output_text.delta\",\"delta\":\"" + new string('x', 65537) + "\"}\n\n"
})
    await Run("bounded/refusal/failed stream handling", async () =>
    {
        var fixture = new Fixture { Stream = stream };
        await fixture.SignIn();
        var events = new List<ChatEvent>();
        await fixture.Provider.CreateSession(new("chatgpt", "", fixture.ConnectionId)).SendAsync("request", new("hello", new("{}"), [], "plain_text"), events.Add);
        var refusal = stream.Contains("refusal.delta");
        Assert(events.Last().Kind == (refusal ? "completed" : "error"), "terminal event");
        if (!refusal)
        {
            var expectedCode = stream.Contains("usage_limit") ? ChatErrorCode.RateLimited
                : stream.Contains("response.completed") ? ChatErrorCode.ResponseIncomplete : ChatErrorCode.ResponseTooLarge;
            Assert(events.Last().ErrorCode == expectedCode, "stream recovery reaches shared frontend");
        }
        Assert(!events.Any(e => e.Text.Contains("secret diagnostic")), "provider diagnostics remain private");
        Assert(fixture.LastRequest.GetProperty("instructions").GetString()!.Contains("Use readable plain text"), "requested presentation retained");
    });

await Run("disconnect cancels active inference without exposing remote errors", async () =>
{
    var fixture = new Fixture { BlockResponses = true, FailRevocation = true };
    await fixture.SignIn();
    var events = new List<ChatEvent>();
    var sending = fixture.Provider.CreateSession(new("chatgpt", "", fixture.ConnectionId)).SendAsync("request", new("hello", new("{}"), []), events.Add);
    await fixture.ResponseStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
    var result = await fixture.Provider.DisconnectAsync("chatgpt", fixture.ConnectionId);
    await sending.WaitAsync(TimeSpan.FromSeconds(5));
    Assert(result.Warning != null && events.Last().Kind == "cancelled", "local clear and cancellation despite failed revocation");
    Assert(!fixture.Store.Value!.Contains("access-secret"), "credentials cleared after failed revocation");
});

await Run("issued registration survives failed token exchange", async () =>
{
    var fixture = new Fixture { Mutation = "invalid-grant" };
    var attempt = await fixture.Provider.BeginSignInAsync();
    var query = Query(attempt.AuthorizationUrl);
    await Callback(query, "state=" + query["state"] + "&code=valid&client_id=oaiapp_fixture");
    var result = await attempt.Completion;
    Assert(result.Readiness != SetupReadiness.Ready && result.ConnectionId != null, "failed exchange preserves registration only");
    var retry = await fixture.Provider.BeginSignInAsync("chatgpt", result.ConnectionId);
    Assert(Query(retry.AuthorizationUrl)["client_id"] == "oaiapp_fixture", "retry reuses issued client");
    retry.Cancel();
    await retry.Completion;
});

Console.WriteLine("All ChatGPT offline protocol checks passed.");

static async Task Run(string name, Func<Task> test) { await test(); Console.WriteLine("PASS " + name); }
static void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
static Dictionary<string, string> Query(string url) => new Uri(url).Query[1..].Split('&').Select(p => p.Split('=', 2)).ToDictionary(p => Uri.UnescapeDataString(p[0]), p => Uri.UnescapeDataString(p[1]));
static async Task Callback(Dictionary<string, string> query, string parameters)
{
    using var http = new HttpClient();
    using var response = await http.GetAsync(query["redirect_uri"] + "?" + parameters);
}

sealed class MemoryStore : IChatGptCredentialStore
{
    public string? Value;
    public Task<string?> ReadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Value);
    public Task WriteAsync(string value, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); Value = value; return Task.CompletedTask; }
}
sealed class Fixture : HttpMessageHandler
{
    readonly RSA rsa = RSA.Create(2048);
    public readonly MemoryStore Store = new();
    public readonly ChatGptProviderService Provider;
    public string Nonce = "";
    public string? ConnectionId;
    public string Mutation = "";
    public string? ExpectedChallenge;
    public string? ExpectedRedirect;
    public int TokenCalls;
    public int RefreshCalls;
    public Action? AfterRefresh;
    public bool RefreshIdentity;
    public int RefreshIdentityLifetimeSeconds = 3600;
    public bool FailKeys;
    public bool MalformedKeys;
    public long RefreshEarliest;
    public string? RefreshScope;
    public string? RefreshError;
    public string? LastRefreshIdentity;
    public string? ResponseError;
    public bool ModelError;
    public int ModelCalls;
    public int ResponseCalls;
    public bool Revoked;
    public bool FailRevocation;
    public bool BlockResponses;
    public TaskCompletionSource ResponseStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public JsonElement LastRequest;
    public string Stream = "data: {\"type\":\"response.output_text.delta\",\"delta\":\"hello\"}\n\ndata: {\"type\":\"response.completed\"}\n\n";
    public Fixture() => Provider = new(new HttpClient(this), Store);
    public async Task SignIn()
    {
        var attempt = await Provider.BeginSignInAsync();
        var query = new Uri(attempt.AuthorizationUrl).Query[1..].Split('&').Select(p => p.Split('=', 2)).ToDictionary(p => Uri.UnescapeDataString(p[0]), p => Uri.UnescapeDataString(p[1]));
        Nonce = query["nonce"];
        using var http = new HttpClient();
        using var response = await http.GetAsync(query["redirect_uri"] + "?state=" + query["state"] + "&code=valid&client_id=oaiapp_fixture");
        var result = await attempt.Completion;
        if (result.Readiness != SetupReadiness.Ready) throw new Exception("fixture sign-in");
        ConnectionId = result.ConnectionId;
    }
    public void Expire(int seconds = -60)
    {
        var root = System.Text.Json.Nodes.JsonNode.Parse(Store.Value!)!;
        root["Profiles"]![0]!["Expires"] = DateTimeOffset.UtcNow.AddSeconds(seconds).ToString("O");
        Store.Value = root.ToJsonString();
    }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        if (path.EndsWith("/token"))
        {
            TokenCalls++;
            if (Mutation == "invalid-grant") return new(HttpStatusCode.BadRequest) { Content = new StringContent("invalid_grant") };
            var form = await request.Content!.ReadAsStringAsync(cancellationToken);
            if (form.Contains("dynamic_agent_client") || !form.Contains("client_id=oaiapp_fixture")) throw new Exception("issued client ID required");
            if (form.Contains("grant_type=refresh_token"))
            {
                RefreshCalls++;
                if (RefreshError != null) return Error(RefreshError);
                if (!form.Contains("refresh_token=" + (RefreshCalls == 1 ? "refresh-secret" : "refresh-rotated"))) throw new Exception("Rotating refresh token was reused.");
                await Task.Delay(30, cancellationToken);
                LastRefreshIdentity = RefreshIdentity ? Jwt() : null;
                AfterRefresh?.Invoke();
                var refreshed = new Dictionary<string, object?> { ["token_type"] = "Bearer", ["access_token"] = "access-secret", ["refresh_token"] = "refresh-rotated", ["id_token"] = LastRefreshIdentity, ["expires_in"] = 3600, ["earliest_refresh_at"] = RefreshEarliest };
                if (RefreshScope != null) refreshed["scope"] = RefreshScope;
                return Json(refreshed);
            }
            if (ExpectedChallenge != null)
            {
                var fields = form.Split('&').Select(p => p.Split('=', 2)).ToDictionary(p => Uri.UnescapeDataString(p[0]), p => Uri.UnescapeDataString(p[1]));
                var challenge = Encode(SHA256.HashData(Encoding.ASCII.GetBytes(fields["code_verifier"])));
                if (challenge != ExpectedChallenge || fields["redirect_uri"] != ExpectedRedirect) throw new Exception("PKCE/callback binding");
            }
            return Json(new { token_type = "Bearer", access_token = "access-secret", refresh_token = "refresh-secret", id_token = Jwt(), scope = Mutation == "scope" ? "openid" : "openid chatgpt.tokens.use.direct", expires_in = 3600 });
        }
        if (path.EndsWith("jwks.json"))
        {
            if (FailKeys) return MalformedKeys ? new(HttpStatusCode.OK) { Content = new StringContent("broken keys") } : Error("temporary_keys_failure");
            var key = rsa.ExportParameters(false);
            return Json(new { keys = new[] { new { kty = "RSA", kid = "fixture", n = Encode(key.Modulus!), e = Encode(key.Exponent!) } } });
        }
        if (path.EndsWith("openid-configuration")) return Json(new { revocation_endpoint = "https://auth.openai.com/api/accounts/oauth/revoke" });
        if (path.EndsWith("/revoke")) { Revoked = true; return new(FailRevocation ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK); }
        if (request.Headers.Authorization?.Parameter != "access-secret") throw new Exception("bearer token missing");
        if (path == "/v1/models")
        {
            ModelCalls++;
            if (ModelError) return Error("subscription_sharing_unsupported_capability", HttpStatusCode.Forbidden);
            return Json(new { models = new[] { new { slug = "hidden", display_name = "Hidden", visibility = "hidden" }, new { slug = "remote-first", display_name = "First", visibility = "list" }, new { slug = "remote-second", display_name = "Second", visibility = "list" } } });
        }
        if (path == "/v1/responses")
        {
            ResponseCalls++;
            if (ResponseError != null) return Error(ResponseError);
            ResponseStarted.TrySetResult();
            if (BlockResponses) await Task.Delay(Timeout.Infinite, cancellationToken);
            LastRequest = JsonSerializer.Deserialize<JsonElement>(await request.Content!.ReadAsStringAsync(cancellationToken));
            return new(HttpStatusCode.OK) { Content = new StringContent(Stream, Encoding.UTF8, "text/event-stream") };
        }
        throw new Exception("Unexpected endpoint " + path);
    }
    string Jwt()
    {
        var header = Encode(JsonSerializer.SerializeToUtf8Bytes(new { alg = Mutation == "algorithm" ? "HS256" : "RS256", kid = Mutation == "key" ? "wrong" : "fixture" }));
        var fields = new Dictionary<string, object>
        {
            ["iss"] = Mutation == "issuer" ? "https://evil.invalid" : "https://auth.openai.com",
            ["aud"] = Mutation == "audience" ? "other" : "oaiapp_fixture",
            ["sub"] = Mutation == "subject" ? "other-subject" : "subject",
            ["nonce"] = Mutation == "nonce" ? "wrong" : Nonce,
            ["exp"] = DateTimeOffset.UtcNow.AddHours(Mutation == "expired" ? -1 : 1).ToUnixTimeSeconds()
        };
        if (Mutation == "omit-nonce") fields.Remove("nonce");
        if (RefreshCalls > 0)
        {
            fields["email"] = "refreshed@example.invalid";
            fields["exp"] = DateTimeOffset.UtcNow.AddSeconds(Mutation == "expired" ? -3600 : RefreshIdentityLifetimeSeconds).ToUnixTimeSeconds();
        }
        if (Mutation == "missing-expiry") fields.Remove("exp");
        if (Mutation == "not-before") fields["nbf"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
        if (Mutation == "issued-in-future") fields["iat"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
        if (Mutation == "authorized-party") fields["azp"] = "wrong";
        var json = JsonSerializer.Serialize(fields);
        if (Mutation == "duplicate-claim") json = json[..^1] + ",\"nonce\":\"" + Nonce + "\"}";
        var claims = Encode(Encoding.UTF8.GetBytes(json));
        var signature = rsa.SignData(Encoding.ASCII.GetBytes(header + "." + claims), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        if (Mutation == "signature") signature[0] ^= 1;
        return header + "." + claims + "." + Encode(signature);
    }
    static HttpResponseMessage Error(string code, HttpStatusCode status = HttpStatusCode.ServiceUnavailable)
    {
        var response = Json(new { error = new { code, param = "model", message = "secret diagnostic" } });
        response.StatusCode = status;
        response.Headers.Add("x-request-id", "req_fixture");
        return response;
    }
    static HttpResponseMessage Json(object value) => new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
    static string Encode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
