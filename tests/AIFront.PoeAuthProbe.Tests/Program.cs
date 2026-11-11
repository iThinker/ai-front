using System.Net;
using System.Text;
using AIFront.PoeAuthProbe;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;

int saved = 0;
var handler = new FixtureHandler();
using var http = new HttpClient(handler);
var clock = new FixtureClock();
var probe = new PoeAuthorization(http, "fixture-client", "http://localhost:5191/callback", (key, token) => { saved++; return Task.CompletedTask; }, clock);
void Check(bool condition, string label) { if (!condition) throw new Exception(label); Console.WriteLine("PASS " + label); }
async Task<string> Begin()
{
    var query = QueryHelpers.ParseQuery(new Uri(await probe.BeginAsync()).Query);
    Check(query["code_challenge_method"] == "S256" && query["scope"] == "apikey:create" && query["code_challenge"].ToString().Length == 43, "PKCE and scope");
    return query["state"].ToString();
}
static QueryCollection Callback(string state, string key = "code", string value = "fixture-code") => new(new Dictionary<string, StringValues> { ["state"] = state, [key] = value });
var state = await Begin();
Check(!await probe.CompleteAsync(Callback("foreign")) && handler.Calls == 0, "foreign state rejected without network");
Check(!await probe.CompleteAsync(new QueryCollection(new Dictionary<string, StringValues> { ["state"] = new StringValues([state, state]), ["code"] = "x" })), "duplicate state rejected");
Check(await probe.CompleteAsync(Callback(state)) && saved == 1, "credential stored");
await probe.CancelAsync();
Check(probe.Status.Phase == "connected" && saved == 1, "late cancellation preserves committed connection");
Check(!await probe.CompleteAsync(Callback(state)) && handler.Calls == 1, "callback one use");
state = await Begin();
Check(!await probe.CompleteAsync(Callback(state, "error", "access_denied")) && saved == 1, "denial preserves credential");
state = await Begin();
await probe.CancelAsync();
Check(!await probe.CompleteAsync(Callback(state)) && saved == 1, "cancelled callback rejected");
state = await Begin();
clock.Now = clock.Now.AddMinutes(6);
Check(!await probe.CompleteAsync(Callback(state)), "expired callback rejected");
handler.Body = "{\"api_key\":\"secret-must-not-appear\",\"api_key_expires_in\":-1}";
state = await Begin();
Check(!await probe.CompleteAsync(Callback(state)) && !probe.Status.Message.Contains("secret"), "invalid expiration redacted");
handler.Body = new string('x', 65537);
state = await Begin();
Check(!await probe.CompleteAsync(Callback(state)) && saved == 1, "oversized response rejected");
handler.Body = "{\"api_key\":\"fixture-key\"}";
state = await Begin();
Check(!await probe.CompleteAsync(Callback(state)) && saved == 1, "missing documented expiry field fails closed");
handler.Body = "{\"api_key\":\"fixture-key\",\"api_key_expires_in\":60}";
state = await Begin();
Check(await probe.CompleteAsync(Callback(state)) && probe.Status.ExpiresAt == clock.Now.AddSeconds(60), "finite expiry retained");
handler.Block = true;
state = await Begin();
var completing = probe.CompleteAsync(Callback(state));
await handler.Started.Task;
await probe.CancelAsync();
Check(!await completing && saved == 2 && probe.Status.Phase == "ready", "cancel during exchange prevents persistence");
await probe.ForgetAsync(() => Task.CompletedTask);
Check(probe.Status.Phase == "ready" && probe.Status.Message.Contains("forgotten"), "forget resets connection status");
Console.WriteLine("All Poe offline scenarios passed.");

sealed class FixtureClock : TimeProvider
{
    public DateTimeOffset Now = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => Now;
}
sealed class FixtureHandler : HttpMessageHandler
{
    public int Calls;
    public bool Block;
    public TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public string Body = "{\"api_key\":\"fixture-key\",\"api_key_expires_in\":null}";
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        if (Block) { Started.TrySetResult(); await Task.Delay(Timeout.Infinite, cancellationToken); }
        if (request.RequestUri?.AbsoluteUri != "https://api.poe.com/token" || request.Method != HttpMethod.Post) throw new Exception();
        var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
        if (form["redirect_uri"] != "http://localhost:5191/callback" || form["code_verifier"].ToString().Length != 43) throw new Exception();
        return new(HttpStatusCode.OK) { Content = new StringContent(Body, Encoding.UTF8, "application/json") };
    }
}
