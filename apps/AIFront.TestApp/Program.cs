using System.Text.Json;
using System.Text.Json.Serialization;
using AIFront.Core;
using AIFront.Providers.Cli;
using AIFront.Providers.ChatGpt;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
var listen = builder.Configuration["urls"] ?? "http://127.0.0.1:5187";
if (!Uri.TryCreate(listen, UriKind.Absolute, out var listenUri) || listenUri.Scheme != "http" || listenUri.Host != "127.0.0.1" || listenUri.AbsolutePath != "/" || !string.IsNullOrEmpty(listenUri.UserInfo) || !string.IsNullOrEmpty(listenUri.Query) || !string.IsNullOrEmpty(listenUri.Fragment))
    throw new InvalidOperationException("The test harness only listens on one 127.0.0.1 HTTP address.");
builder.WebHost.UseUrls(listen);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 64 * 1024);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var app = builder.Build();
var harness = new Harness(app.Environment.ContentRootPath);
app.Lifetime.ApplicationStopping.Register(harness.Close);
app.Use(async (context, next) =>
{
    var host = context.Request.Host;
    if (host.Host != "127.0.0.1" || host.Port != context.Connection.LocalPort)
    {
        context.Response.StatusCode = 403;
        return;
    }
    var origin = context.Request.Headers.Origin.ToString();
    var expectedOrigin = $"http://{host}";
    if ((origin.Length > 0 && origin != expectedOrigin) ||
        (!HttpMethods.IsGet(context.Request.Method) && (origin != expectedOrigin || context.Request.Headers["X-AIFront-Test"] != "1")))
    {
        context.Response.StatusCode = 403;
        return;
    }
    context.Response.Headers.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self'; connect-src 'self'; img-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
var launchId = Guid.NewGuid().ToString("N");
app.MapGet("/api/state", () =>
{
    var state = ResponsePresentation.State(harness.State);
    state["accountLaunchUrl"] = "/account/launch/" + launchId;
    return Results.Ok(state);
});
app.MapGet("/account/launch/{id}", async (string id, string provider, string? account, HttpContext context) =>
{
    if (id != launchId || context.Request.Headers["Sec-Fetch-Site"] == "cross-site")
        return Results.StatusCode(403);
    var attempt = await harness.BeginSignInAsync(account, provider);
    return attempt == null ? Results.Content("Sign-in could not start. Return to AI-front and try again.", "text/plain") : Results.Redirect(attempt.AuthorizationUrl);
});
app.MapGet("/account/fixture/{id}", (string id, HttpContext context) =>
{
    if (!harness.CompleteFixtureSignIn(id)) return Results.StatusCode(410);
    return Results.Content("<!doctype html><title>Offline sign-in complete</title><p>Offline sign-in handoff completed. Return to AI-front. You can close this tab.</p>", "text/html");
});
app.MapPost("/api/command", async (Command command) =>
{
    try
    {
        await harness.Command(command);
        return Results.Ok(new { ok = true });
    }
    catch
    {
        return Results.BadRequest(new { error = "The command could not be completed." });
    }
});
app.MapGet("/api/development", () => Results.Ok(harness.Development));
app.MapPut("/api/development", (DevelopmentInput input) =>
{
    try
    {
        harness.Configure(input);
        return Results.Ok(new { ok = true });
    }
    catch
    {
        return Results.BadRequest(new { error = "Invalid developer settings." });
    }
});
app.Run();

record Command(string Type, string? Id, string? Path, string? Text);
record DevelopmentInput(string Mode, string Scenario, string Context, string Guidance, bool Reset);
record DevelopmentState(string Mode, string Scenario, string Context, string Guidance, ChatRequest? LastFixtureRequest);

sealed class Harness : IContextSource
{
    readonly object gate = new();
    readonly string root;
    readonly MemorySettings fixtureSettings = new();
    readonly FileSettings installedSettings;
    AiFrontViewModel vm;
    bool stopping;
    FixtureService fixture;
    string mode = "fixture", scenario = "success", context = "{\"application\":\"AI-front test app\",\"environment\":\"sandbox\",\"status\":\"ready\"}", guidance = "Give a concise answer using the supplied context.";
    public Harness(string contentRoot)
    {
        root = Path.GetFullPath(Path.Combine(contentRoot, "../.."));
        installedSettings = new FileSettings(Environment.GetEnvironmentVariable("AIFRONT_SETTINGS_PATH") ?? Path.Combine(root, ".local/aifront/settings.json"));
        fixture = new FixtureService(scenario);
        vm = Create();
    }
    AiFrontViewModel Create()
    {
        var cli = new CliProviderService(new Dictionary<string, string>
        {
            ["codex"] = CodexHostPath(),
            ["antigravity"] = Path.Combine(root, ".local/tools/antigravity/agy"),
            ["copilot"] = Path.Combine(root, ".local/tools/copilot/bin/copilot"),
            ["claude"] = Path.Combine(root, ".local/tools/claude-inspect/claude")
        });
        var descriptors = new[] { ChatGptProviderService.Descriptor }.Concat(CliProviderService.Providers).ToArray();
        IProviderService service = fixture;
        if (mode != "fixture")
        {
            var routes = CliProviderService.Providers.ToDictionary(p => p.Id, _ => (IProviderService)cli);
            routes["chatgpt"] = new ChatGptProviderService();
            service = new CompositeProviderService(routes);
        }
        return new(descriptors, mode == "fixture" ? fixtureSettings : installedSettings, this, service);
    }
    public Task<AccountSignInAttempt?> BeginSignInAsync(string? accountId, string providerId) => vm.BeginSignInAsync(accountId, providerId);
    public bool CompleteFixtureSignIn(string id) => mode == "fixture" && fixture.CompleteSignIn(id);
    static string CodexHostPath()
    {
        var configured = Environment.GetEnvironmentVariable("AIFRONT_CODEX_PATH");
        if (!string.IsNullOrWhiteSpace(configured)) return configured;
        if (!OperatingSystem.IsMacOS()) return "";
        var cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/Application Support/Code/agent-host/sdk-cache/codex");
        var arm = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64;
        var platform = arm ? "darwin-arm64" : "darwin-x64";
        var vendor = arm ? "aarch64-apple-darwin" : "x86_64-apple-darwin";
        try
        {
            if (!Directory.Exists(cache)) return "";
            return Directory.EnumerateDirectories(cache).Take(32)
                .OrderByDescending(path => Version.TryParse(Path.GetFileName(path), out var version) ? version : new Version())
                .Select(path => Path.Combine(path, platform, "node_modules/@openai", "codex-" + platform, "vendor", vendor, "bin/codex"))
                .FirstOrDefault(File.Exists) ?? "";
        }
        catch (IOException) { return ""; }
        catch (UnauthorizedAccessException) { return ""; }
    }
    public AiFrontState State { get { lock (gate) return vm.State; } }
    public DevelopmentState Development { get { lock (gate) return new(mode, scenario, context, guidance, fixture.LastRequest); } }
    public Task<ContextSnapshot> CaptureAsync(CancellationToken cancellationToken = default)
    {
        lock (gate) return Task.FromResult(new ContextSnapshot(context, guidance));
    }
    public void Configure(DevelopmentInput input)
    {
        if (input.Mode is not ("fixture" or "installed") || input.Scenario is not ("success" or "error" or "slow" or "invalidsetup" or "rich" or "jsonwrapper" or "jsondata" or "unsafe" or "signinerror" or "signinexpired" or "signinslow") || input.Context == null || input.Guidance == null || input.Context.Length + input.Guidance.Length > 20000) throw new ArgumentException();
        AiFrontViewModel previous;
        lock (gate)
        {
            if (stopping) throw new InvalidOperationException();
            bool replace = input.Reset || mode != input.Mode;
            context = input.Context;
            guidance = input.Guidance;
            scenario = input.Scenario;
            if (!replace)
            {
                fixture.Scenario = scenario;
                return;
            }
            previous = vm;
            mode = input.Mode;
            fixtureSettings.Clear();
            fixture = new FixtureService(scenario);
            vm = Create();
        }
        previous.Close();
    }
    public void Close()
    {
        AiFrontViewModel current;
        lock (gate)
        {
            stopping = true;
            current = vm;
        }
        current.Close();
    }
    public async Task Command(Command command)
    {
        AiFrontViewModel current;
        lock (gate)
        {
            if (stopping) throw new InvalidOperationException();
            current = vm;
        }
        switch (command.Type)
        {
            case "open":
                await current.OpenAsync();
                break;
            case "select":
                current.SelectProvider(command.Id ?? "");
                break;
            case "configure-provider":
                current.ConfigureProvider();
                break;
            case "continue-account":
                await current.ContinueAccountAsync(command.Id ?? "");
                break;
            case "discover":
                current.RediscoverCandidatePath();
                break;
            case "confirm":
                await current.ConfirmSetupAsync(command.Path ?? "");
                break;
            case "cancel-sign-in":
                current.CancelSignIn();
                break;
            case "disconnect":
                await current.DisconnectAsync();
                break;
            case "settings":
                current.ShowSettings();
                break;
            case "providers":
                current.ShowProviders();
                break;
            case "back":
                current.Back();
                break;
            case "draft":
                current.SetDraft(command.Text ?? "");
                break;
            case "send":
                _ = current.SendAsync(command.Text ?? "");
                break;
            case "retry":
                _ = current.RetryAsync();
                break;
            case "stop":
                current.Stop();
                break;
            case "close":
                current.Close();
                break;
            default: throw new ArgumentException();
        }
    }
}
sealed class MemorySettings : ISettingsStore
{
    ProviderConfig? config;
    public Task<ProviderConfig?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(config);
    public Task SaveAsync(ProviderConfig value, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        config = value;
        return Task.CompletedTask;
    }
    public void Clear() => config = null;
}
sealed class FileSettings(string path) : ISettingsStore
{
    static readonly JsonSerializerOptions JsonOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    public async Task<ProviderConfig?> LoadAsync(CancellationToken cancellationToken = default) => File.Exists(path) ? JsonSerializer.Deserialize<ProviderConfig>(await File.ReadAllTextAsync(path, cancellationToken)) : null;
    public async Task SaveAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(config, JsonOptions), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temp, path, true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
sealed class FixtureService(string initialScenario) : IProviderService, IAccountProviderService, IChatSession
{
    int attempts;
    readonly List<ProviderAccount> accounts = new();
    string? pendingAccount;
    public Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string providerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProviderAccount>>(accounts.ToArray());
    bool signedIn;
    string? signInId;
    TaskCompletionSource<ProviderSetupResult>? signIn;
    public Task<AccountSignInAttempt> BeginSignInAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default)
    {
        pendingAccount = accountId;
        var pending = signIn = new(TaskCreationOptions.RunContinuationsAsynchronously);
        signInId = Guid.NewGuid().ToString("N");
        var id = signInId;
        return Task.FromResult(new AccountSignInAttempt("/account/fixture/" + id, pending.Task, () =>
        {
            pending.TrySetCanceled();
            if (signInId == id) signInId = null;
        }));
    }
    public bool CompleteSignIn(string id)
    {
        if (id != signInId || signIn?.Task.IsCompleted != false) return false;
        signInId = null;
        if (Scenario == "signinslow") return true;
        signedIn = Scenario is not ("signinerror" or "signinexpired");
        var connectionId = pendingAccount ?? Guid.NewGuid().ToString("N");
        if (signedIn)
        {
            var index = accounts.FindIndex(a => a.Id == connectionId);
            if (index < 0) accounts.Add(new(connectionId, "Demo account " + (accounts.Count + 1), true));
            else accounts[index] = accounts[index] with { Connected = true };
        }
        signIn.TrySetResult(signedIn ? new(SetupReadiness.Ready, ConnectionId: connectionId) : new(SetupReadiness.NeedsSetup, Scenario == "signinexpired" ? "Sign-in expired. Try again." : "Your account has not granted plan permission. Continue with ChatGPT to review access."));
        return true;
    }
    public Task<ProviderDisconnectResult> DisconnectAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default)
    {
        signedIn = false;
        var index = accounts.FindIndex(a => a.Id == accountId);
        if (index >= 0) accounts[index] = accounts[index] with { Connected = false };
        return Task.FromResult(new ProviderDisconnectResult());
    }

    public string Scenario { get; set; } = initialScenario;
    public ChatRequest? LastRequest { get; private set; }
    public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(Scenario == "invalidsetup" || config.ProviderId == "chatgpt" && !signedIn ? SetupReadiness.NeedsSetup : SetupReadiness.Ready);
    public IChatSession CreateSession(ProviderConfig config) => this;
    public async Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
    {
        LastRequest = request;
        await Task.Delay(350, cancellationToken);
        if (Scenario == "error" && Interlocked.Increment(ref attempts) == 1)
        {
            onEvent(new(requestId, "error", "Fixture request failed. Try again."));
            return;
        }
        var answer = Scenario switch
        {
            "rich" => """
                ## Context available

                You’re using **AI-front test app**.

                1. Context is automatic.
                2. Your account stays with the provider.

                - Read the [product guide](https://example.com/guide).
                - Keep `status` readable.

                ```json
                {
                  "application": "AI-front test app",
                  "status": "ready"
                }
                ```

                > You can keep drafting while waiting.

                Formula source: $a < b$.

                $$
                E = mc^2
                $$
                """,
            "jsonwrapper" => """{"response":"You’re using the AI-front test app."}""",
            "jsondata" => """{"application":"AI-front test app","status":"ready","response":"data field"}""",
            "unsafe" => """
                Safe **answer**.

                <script>window.providerExecuted = true</script>

                <img src="https://tracking.example/pixel" onerror="window.providerExecuted = true">

                [Unsafe link](javascript:alert(1))

                <javascript:alert(2)>

                <mailto:owner@example.com>

                ![Remote image](https://tracking.example/markdown-image)

                [Safe guide](https://example.com/guide)

                <https://example.com/autolink>
                """,
            _ => null
        };
        if (answer != null)
        {
            var midpoint = answer.Length / 2;
            var format = Scenario == "jsondata" ? "json" : "markdown";
            onEvent(new(requestId, "delta", answer[..midpoint], format));
            await Task.Delay(350, cancellationToken);
            onEvent(new(requestId, "completed", answer[midpoint..], format));
            return;
        }
        onEvent(new(requestId, "delta", "Fixture response: "));
        await Task.Delay(Scenario == "slow" ? 10000 : 350, cancellationToken);
        onEvent(new(requestId, "completed", "I can help with your request."));
    }
    public void Cancel(string requestId) { }
}
