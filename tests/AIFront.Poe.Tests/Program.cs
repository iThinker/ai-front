using System.Net;
using System.Text;
using System.Text.Json;
using AIFront.Core;
using AIFront.Credentials;
using AIFront.Providers.Poe;

var store = new MemoryStore();
var handler = new Fixture();
var provider = new PoeProviderService(new HttpClient(handler), "fixture-client", "http://localhost:5191/callback", store);
var config = new ProviderConfig("poe", "");
Check((await provider.CheckSetupAsync(config)).Readiness == SetupReadiness.Ready, "legacy credential reuse");
var account = (await provider.ListAccountsAsync("poe")).Single();
config = config with { ConnectionId = account.Id, ModelId = "fixture-text" };
var models = await provider.GetModelsAsync(config);
Check(models.Count == 1 && models[0].PriceDescription!.Contains("does not mean free"), "catalog filtering and unknown price");
Check(models[0].Description is null && models[0].Publisher is null && models[0].DisplayName == "fixture-text", "optional catalog metadata and stable model identity");
handler.Catalog = JsonSerializer.Serialize(new { data = new object[]
{
    new { id = "described", description = "  Helpful\n\tmodel\u0000 details\u202E  ", owned_by = " Maker\n Name ", display_name = "Undocumented name", architecture = new { input_modalities = new[] { "text" }, output_modalities = new[] { "text" } } },
    new { id = "malformed", description = new { secret = "ignored" }, owned_by = 42, architecture = new { input_modalities = new[] { "text" }, output_modalities = new[] { "text" } } },
    new { id = "bounded", description = new string('d', 10000), owned_by = new string('p', 1000), architecture = new { input_modalities = new[] { "text" }, output_modalities = new[] { "text" } } },
    new { id = "bad-architecture", architecture = "text" }, 42
} });
var describedModels = await provider.GetModelsAsync(config);
Check(describedModels.Count == 3 && describedModels[0].DisplayName == "described" && describedModels[0].Description == "Helpful model details" && describedModels[0].Publisher == "Maker Name", "documented metadata normalized without undocumented display name");
Check(describedModels[1].Description is null && describedModels[1].Publisher is null, "malformed optional metadata ignored");
Check(describedModels[2].Description!.Length == 2000 && describedModels[2].Publisher!.Length == 160, "catalog metadata bounded");
Check(handler.Inference == 0, "setup does not infer");
var session = provider.CreateSession(config);
var request = new ChatRequest("hello", new("{\"view\":\"fixture\"}"), [new("prior", "answer")]);
var events = new List<ChatEvent>();
await session.SendAsync("ok", request, events.Add);
Check(events.Any(e => e.Kind == "delta" && e.Text == "hello") && events.Last().Kind == "completed", "stream completion");
Check(handler.Payload!.Contains("fixture-text") && handler.Payload.Contains("fixture") && !handler.Payload.Contains("temperature") && handler.Payload.Contains("\"tool_choice\":\"none\""), "bounded context and provider defaults");
using (var payload = JsonDocument.Parse(handler.Payload!))
{
    var body = payload.RootElement;
    var input = body.GetProperty("input");
    Check(body.GetProperty("stream").GetBoolean() && !body.GetProperty("store").GetBoolean(), "stream without response storage");
    Check(input.GetArrayLength() == 3 && input[0].GetProperty("role").GetString() == "user" && input[1].GetProperty("role").GetString() == "assistant" && input[2].GetProperty("content").GetString() == "hello", "ordered Responses message history");
    Check(body.GetProperty("instructions").GetString()!.Contains(request.Context.Json), "host context included as instructions");
}
handler.Stream = "data: {\"type\":\"error\",\"code\":\"insufficient_credits\",\"message\":\"private-synthetic-detail\"}\n\n";
events.Clear();
await session.SendAsync("credits", request, events.Add);
Check(events.Last().Kind == "error" && events.Last().ErrorCode == ChatErrorCode.InsufficientCredits && events.Last().Text.Contains("point balance") && !events.Last().Text.Contains("private-synthetic-detail"), "stream error mapped without provider text");
handler.Stream = "data: {\"type\":\"response.output_text.delta\",\"delta\":\"partial\"}\n\ndata: [DONE]\n\n";
events.Clear();
await session.SendAsync("partial", request, events.Add);
Check(events.Last().Kind == "error", "partial output cannot succeed");
handler.Stream = "data: {\"type\":\"response.reasoning_text.delta\",\"delta\":\"private\"}\n\ndata: {\"type\":\"response.refusal.delta\",\"delta\":\"No\"}\n\ndata: {\"type\":\"response.completed\",\"response\":{\"status\":\"completed\"}}\n\n";
events.Clear();
await session.SendAsync("refusal", request, events.Add);
Check(string.Concat(events.Where(e => e.Kind == "delta").Select(e => e.Text)) == "No", "assistant refusal only");
handler.Stream = "data: {\"type\":\"response.output_text.delta\",\"delta\":\"" + new string('x', 65537) + "\"}\n\n";
events.Clear();
await session.SendAsync("oversize", request, events.Add);
Check(events.Last().Kind == "error" && events.All(e => e.Kind != "delta"), "oversized text rejected before emission");
using (var cancelled = new CancellationTokenSource())
{
    cancelled.Cancel();
    events.Clear();
    await session.SendAsync("cancel", request, events.Add, cancelled.Token);
    Check(events.Last().Kind == "cancelled", "cancelled request remains cancelled");
}
handler.Status = HttpStatusCode.Unauthorized;
events.Clear();
await session.SendAsync("unauthorized", request, events.Add);
Check(events.Last().Kind == "error" && events.Last().Text.Contains("Reconnect"), "authentication repair");
handler.Status = HttpStatusCode.Forbidden;
events.Clear();
await session.SendAsync("forbidden", request, events.Add);
Check(events.Last().Kind == "error" && events.Last().Text.Contains("choose another model") && !events.Last().Text.Contains("Reconnect"), "model permission repair");
foreach (var (status, code) in new[] { (HttpStatusCode.BadRequest, ChatErrorCode.InvalidRequest), (HttpStatusCode.NotFound, ChatErrorCode.ModelUnavailable), (HttpStatusCode.ServiceUnavailable, ChatErrorCode.ProviderUnavailable) })
{
    handler.Status = status;
    events.Clear();
    await session.SendAsync("status-" + (int)status, request, events.Add);
    Check(events.Last().Kind == "error" && events.Last().ErrorCode == code && events.Last().Text.Contains("HTTP " + (int)status), "sanitized status diagnostic " + status);
}
handler.Status = HttpStatusCode.OK;
store.Json = "{\"ApiKey\":\"different-synthetic-key\",\"ExpiresAt\":null}";
Check((await provider.CheckSetupAsync(config)).Readiness == SetupReadiness.NeedsSetup, "changed credential invalidates old config");
var calls = handler.Inference;
events.Clear();
await session.SendAsync("changed", request, events.Add);
Check(events.Last().Kind == "error" && calls == handler.Inference, "old session cannot use changed account");
store.Json = "{\"ApiKey\":\"synthetic\",\"ExpiresAt\":\"2000-01-01T00:00:00Z\"}";
Check((await provider.CheckSetupAsync(new("poe", ""))).Readiness == SetupReadiness.NeedsSetup, "expiry repair");
Console.WriteLine("Poe offline protocol checks passed.");
static void Check(bool value, string name) { if (!value) throw new Exception(name); }
sealed class MemoryStore : ICredentialStore
{
    public string? Json = "{\"ApiKey\":\"synthetic\",\"ExpiresAt\":null}";
    public Task<string?> ReadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Json);
    public Task WriteAsync(string value, CancellationToken cancellationToken = default) { Json = value; return Task.CompletedTask; }
    public Task DeleteAsync(CancellationToken cancellationToken = default) { Json = null; return Task.CompletedTask; }
}
sealed class Fixture : HttpMessageHandler
{
    public string? Catalog;
    public int Inference;
    public HttpStatusCode Status = HttpStatusCode.OK;
    public string? Payload;
    public string Stream = "data: {\"type\":\"response.output_text.delta\",\"delta\":\"hello\"}\n\ndata: {\"type\":\"response.completed\",\"response\":{\"status\":\"completed\"}}\n\n";
    static void CheckRequest(HttpRequestMessage request)
    {
        if (request.RequestUri != new Uri("https://api.poe.com/v1/responses") || request.Method != HttpMethod.Post || request.Headers.Authorization?.Scheme != "Bearer")
            throw new Exception("Responses request contract");
    }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri!.AbsolutePath == "/v1/models")
        {
            if (request.Headers.Authorization is not null) throw new Exception("Public catalog must not send credential");
            return new(HttpStatusCode.OK) { Content = new StringContent(Catalog ?? "{\"data\":[{\"id\":\"fixture-text\",\"architecture\":{\"input_modalities\":[\"text\"],\"output_modalities\":[\"text\"]},\"pricing\":null},{\"id\":\"image\",\"architecture\":{\"input_modalities\":[\"text\"],\"output_modalities\":[\"image\"]}}]}") };
        }
        CheckRequest(request);
        Inference++;
        Payload = await request.Content!.ReadAsStringAsync(cancellationToken);
        return new(Status) { Content = new StringContent(Stream, Encoding.UTF8, "text/event-stream") };
    }
}
