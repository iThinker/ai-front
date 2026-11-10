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
    Assert(returningQuery["client_id"] == "oaiapp_fixture" && returningQuery["ext_agent_host_id"] == query["ext_agent_host_id"] && !returningQuery.ContainsKey("id_token_hint"), "retained registration without signed-out hint");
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
    Assert(events.Last().Kind == "error" && events.All(e => e.Kind != "completed"), "interrupted stream not success");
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
                if (!form.Contains("refresh_token=refresh-secret")) throw new Exception("Rotating refresh token was reused.");
                await Task.Delay(30, cancellationToken);
                return Json(new { token_type = "Bearer", access_token = "access-secret", refresh_token = "refresh-rotated", expires_in = 3600 });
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
            var key = rsa.ExportParameters(false);
            return Json(new { keys = new[] { new { kty = "RSA", kid = "fixture", n = Encode(key.Modulus!), e = Encode(key.Exponent!) } } });
        }
        if (path.EndsWith("openid-configuration")) return Json(new { revocation_endpoint = "https://auth.openai.com/api/accounts/oauth/revoke" });
        if (path.EndsWith("/revoke")) { Revoked = true; return new(FailRevocation ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK); }
        if (request.Headers.Authorization?.Parameter != "access-secret") throw new Exception("bearer token missing");
        if (path == "/v1/models") return Json(new { models = new[] { new { slug = "hidden", display_name = "Hidden", visibility = "hidden" }, new { slug = "remote-first", display_name = "First", visibility = "list" }, new { slug = "remote-second", display_name = "Second", visibility = "list" } } });
        if (path == "/v1/responses")
        {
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
            ["sub"] = "subject",
            ["nonce"] = Mutation == "nonce" ? "wrong" : Nonce,
            ["exp"] = DateTimeOffset.UtcNow.AddHours(Mutation == "expired" ? -1 : 1).ToUnixTimeSeconds()
        };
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
    static HttpResponseMessage Json(object value) => new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
    static string Encode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
