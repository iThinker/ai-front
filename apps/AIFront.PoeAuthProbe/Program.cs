using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using AIFront.Credentials;
using AIFront.Desktop;
using AIFront.Providers.Poe;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 5191));
var app = builder.Build();
var clientId = Environment.GetEnvironmentVariable("AIFRONT_POE_CLIENT_ID")?.Trim();
var vault = new NativeCredentialStore("Poe", "AI-front-auth-probe:" + clientId);
var browserLauncher = new SystemBrowserLauncher();
var browserToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(25) };
var probe = new PoeAuthorization(http, clientId ?? "", "http://localhost:5191/callback", async (credential, cancellation) =>
{
    await using var lease = await vault.AcquireAsync(cancellation);
    await vault.WriteAsync(JsonSerializer.Serialize(credential), cancellation);
});
app.Lifetime.ApplicationStopping.Register(() => probe.CancelAsync().GetAwaiter().GetResult());

app.Use(async (context, next) =>
{
    var host = context.Request.Host;
    if (host.Port != 5191 || host.Host is not ("localhost" or "127.0.0.1"))
    {
        context.Response.StatusCode = 403;
        return;
    }
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'";
    if (context.Request.Path.StartsWithSegments("/api") && context.Request.Method == "POST")
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (origin != $"http://{host}" || context.Request.Headers["X-Probe-Token"] != browserToken)
        {
            context.Response.StatusCode = 403;
            return;
        }
    }
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/status", async () =>
{
    bool saved = false;
    bool hasCredential = false;
    DateTimeOffset? expires = null;
    string? storageError = null;
    try
    {
        await using var lease = await vault.AcquireAsync();
        var value = await vault.ReadAsync();
        if (!string.IsNullOrEmpty(value))
        {
            hasCredential = true;
            var credential = JsonSerializer.Deserialize<PoeCredential>(value);
            expires = credential?.ExpiresAt;
            saved = credential is not null && (expires is null || expires > DateTimeOffset.UtcNow);
        }
    }
    catch { storageError = "Protected storage is unavailable. Connection cannot be persisted until it is available."; }
    return Results.Json(new { status = probe.Status, configured = !string.IsNullOrWhiteSpace(clientId), saved, hasCredential, expires, storageError, token = browserToken });
});
app.MapPost("/api/connect", async () =>
{
    if (string.IsNullOrWhiteSpace(clientId))
        return Results.BadRequest(new { message = "Set AIFRONT_POE_CLIENT_ID before starting the probe." });
    try
    {
        var address = await probe.BeginAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        await browserLauncher.OpenAsync(new Uri(address), timeout.Token);
        return Results.Ok(new { started = true });
    }
    catch
    {
        await probe.CancelAsync();
        return Results.Problem("The default browser could not be opened. Try connecting again.");
    }
});
app.MapPost("/api/cancel", async () => { await probe.CancelAsync(); return Results.NoContent(); });
app.MapPost("/api/forget", async () =>
{
    try
    {
        await probe.ForgetAsync(async () =>
        {
            await using var lease = await vault.AcquireAsync();
            await vault.DeleteAsync();
        });
        return Results.NoContent();
    }
    catch { return Results.Problem("Protected local storage could not be cleared."); }
});
app.MapGet("/callback", async (HttpContext context) =>
{
    await probe.CompleteAsync(context.Request.Query.ToDictionary(pair => pair.Key, pair => pair.Value.Select(value => value ?? "").ToArray()));
    return Results.Redirect("/");
});
await app.RunAsync();
