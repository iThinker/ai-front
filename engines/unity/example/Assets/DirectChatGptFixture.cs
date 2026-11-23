using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Security.Cryptography;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AIFront.Core;
using AIFront.Providers.ChatGpt;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Opt-in developer fixture: real direct adapter, synthetic credentials and HTTP only.</summary>
public sealed class DirectChatGptFixture : HttpMessageHandler
{
    public const string AccountId = "synthetic-unity-account";
    private readonly RSA signingKey = RSA.Create(2048);
    private string nonce;
    public string Callback(string authorization)
    {
        var query = new Uri(authorization).Query.Substring(1).Split('&').Select(v => v.Split(new[] { '=' }, 2)).ToDictionary(v => Uri.UnescapeDataString(v[0]), v => Uri.UnescapeDataString(v[1]));
        nonce = query["nonce"];
        return query["redirect_uri"] + "?code=synthetic-code&client_id=synthetic-client&state=" + Uri.EscapeDataString(query["state"]);
    }
    private static string Encode(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private string Identity()
    {
        string header = Encode(Encoding.UTF8.GetBytes("{\"alg\":\"RS256\",\"kid\":\"synthetic-key\"}"));
        string payload = Encode(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new { iss = "https://auth.openai.com", aud = "synthetic-client", sub = "synthetic-subject", email = "synthetic@example.invalid", nonce, exp = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds(), iat = DateTimeOffset.UtcNow.ToUnixTimeSeconds() })));
        string content = header + "." + payload;
        return content + "." + Encode(signingKey.SignData(Encoding.ASCII.GetBytes(content), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
    }
    public int TokenExchanges { get; private set; }
    public int Inferences { get; private set; }
    public int Cancelled { get; private set; }
    public string Instructions { get; private set; }
    public readonly Store Credentials = new Store();
    public ChatGptProviderService CreateService() => new ChatGptProviderService(new HttpClient(this), Credentials, "Harbor Adventure (offline QA)");
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri.AbsolutePath == "/api/accounts/oauth/token")
        {
            TokenExchanges++;
            return Json(JsonConvert.SerializeObject(new { token_type = "Bearer", access_token = "synthetic-access", refresh_token = "synthetic-rotated-refresh", id_token = Identity(), scope = "chatgpt.tokens.use.direct", expires_in = 3600 }));
        }
        if (request.RequestUri.AbsolutePath == "/.well-known/jwks.json")
        {
            var key = signingKey.ExportParameters(false);
            return Json(JsonConvert.SerializeObject(new { keys = new[] { new { kty = "RSA", kid = "synthetic-key", use = "sig", alg = "RS256", n = Encode(key.Modulus), e = Encode(key.Exponent) } } }));
        }
        if (request.RequestUri.AbsolutePath == "/v1/models") return Json("{\"models\":[{\"slug\":\"synthetic-model\",\"display_name\":\"Synthetic model\",\"visibility\":\"list\"}]}");
        if (request.RequestUri.AbsolutePath != "/v1/responses") throw new InvalidOperationException("Unapproved synthetic HTTP route");
        Inferences++;
        var body = JObject.Parse(await request.Content.ReadAsStringAsync());
        if ((bool?)body["store"] != false || (bool?)body["stream"] != true || body["tools"] != null) throw new InvalidOperationException("Direct request contract changed");
        Instructions = (string)body["instructions"];
        string prompt = (string)body["input"].Last["content"];
        if (prompt.Contains("slow"))
        {
            try { await Task.Delay(30000, cancellationToken); }
            catch (OperationCanceledException) { Cancelled++; throw; }
        }
        if (prompt.Contains("limit")) return Json("{\"error\":{\"code\":\"subscription_sharing_usage_limit_exceeded\",\"message\":\"private diagnostic must not render\"}}", (HttpStatusCode)429);
        var stream = "data: {\"type\":\"response.output_text.delta\",\"delta\":\"**Direct native reply**\"}\n\n";
        if (!prompt.Contains("interrupted")) stream += "data: {\"type\":\"response.completed\"}\n\n";
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(stream, Encoding.UTF8, "text/event-stream") };
    }
    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) => new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    public sealed class Store : IChatGptCredentialStore
    {
        public string Value = JsonConvert.SerializeObject(new
        {
            HostId = "urn:uuid:synthetic-unity-only",
            Profiles = new[] { new { Id = AccountId, ClientId = "synthetic-client", Subject = "synthetic-subject", Email = "synthetic@example.invalid", AccessToken = "synthetic-access", RefreshToken = "synthetic-refresh", IdToken = (string)null, Scope = "chatgpt.tokens.use.direct", Expires = DateTimeOffset.UtcNow.AddMinutes(-1), Revision = "synthetic-revision" } }
        });
        public Task<string> ReadAsync(CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); return Task.FromResult(Value); }
        public Task WriteAsync(string value, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); Value = value; return Task.CompletedTask; }
    }
}
