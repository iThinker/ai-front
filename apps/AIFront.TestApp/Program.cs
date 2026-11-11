using System.Text.Json;
using System.Text.Json.Serialization;
using AIFront.Core;
using AIFront.Providers.Cli;
using AIFront.Providers.ChatGpt;
using AIFront.Providers.Poe;
using AIFront.Desktop;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
var listen = builder.Configuration["urls"] ?? "http://127.0.0.1:5187";
if (!Uri.TryCreate(listen, UriKind.Absolute, out var listenUri) || listenUri.Scheme != "http" || listenUri.Host != "127.0.0.1" || listenUri.AbsolutePath != "/" || !string.IsNullOrEmpty(listenUri.UserInfo) || !string.IsNullOrEmpty(listenUri.Query) || !string.IsNullOrEmpty(listenUri.Fragment))
    throw new InvalidOperationException("The test harness only listens on one 127.0.0.1 HTTP address.");
builder.WebHost.UseUrls(listen);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 64 * 1024);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<ISystemBrowserLauncher, SystemBrowserLauncher>();
var app = builder.Build();
var harness = new Harness(app.Environment.ContentRootPath, listenUri.Port);
app.Lifetime.ApplicationStopping.Register(harness.Close);
app.Use(async (context, next) =>
{
    var host = context.Request.Host;
    if (host.Host is not ("127.0.0.1" or "localhost") || host.Port != context.Connection.LocalPort)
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
var manualAttempts = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();
app.MapGet("/api/state", () => Results.Ok(ResponsePresentation.State(harness.State)));
var fixtureBrowserRequests = new List<string>();
var fixtureBrowserFailure = false;
app.MapPost("/api/browser/open", async (BrowserOpen input, ISystemBrowserLauncher launcher) =>
{
    if (!Uri.TryCreate(input.Url, UriKind.Absolute, out var address) || !SystemBrowserLauncher.IsSupportedAddress(address))
        return Results.BadRequest(new { error = "Only HTTP and HTTPS links without embedded credentials can open." });
    try
    {
        if (harness.Development.Mode == "fixture")
        {
            lock (fixtureBrowserRequests) fixtureBrowserRequests.Add(address.AbsoluteUri);
            if (fixtureBrowserFailure) throw new InvalidOperationException();
        }
        else await launcher.OpenAsync(address);
        return Results.Ok(new { opened = true, simulated = harness.Development.Mode == "fixture" });
    }
    catch
    {
        return Results.Json(new { error = "The default browser could not open. Try the link again, or copy its address into your browser." }, statusCode: 502);
    }
});
app.MapGet("/api/development/browser", () =>
{
    if (harness.Development.Mode != "fixture") return Results.NotFound();
    lock (fixtureBrowserRequests) return Results.Ok(new { urls = fixtureBrowserRequests.ToArray(), fail = fixtureBrowserFailure });
});
app.MapPut("/api/development/browser", (BrowserFixture input) =>
{
    if (harness.Development.Mode != "fixture") return Results.NotFound();
    lock (fixtureBrowserRequests) fixtureBrowserRequests.Clear();
    fixtureBrowserFailure = input.Fail;
    return Results.Ok(new { ok = true });
});
app.MapPost("/api/account/start", async (AccountStart input, ISystemBrowserLauncher launcher) =>
{
    var attempt = await harness.BeginSignInAsync(input.Account, input.Provider);
    if (attempt == null) return Results.BadRequest(new { error = "Sign-in could not start. Try again." });
    if (harness.CompleteFixtureAttempt(attempt.AuthorizationUrl)) return Results.Ok(new { started = true });
    try
    {
        await launcher.OpenAsync(new Uri(attempt.AuthorizationUrl));
        return Results.Ok(new { started = true });
    }
    catch
    {
        var token = Guid.NewGuid().ToString("N");
        manualAttempts.Clear();
        manualAttempts[token] = attempt.AuthorizationUrl;
        _ = attempt.Completion.ContinueWith(_ => manualAttempts.TryRemove(token, out var ignored), TaskScheduler.Default);
        return Results.Ok(new { started = false, manualUrl = $"http://localhost:{listenUri.Port}/account/manual/{token}", error = "The default browser could not open. Copy this local link into your external browser, or cancel and retry." });
    }
});
app.MapGet("/account/manual/{token}", (string token) => manualAttempts.TryRemove(token, out var address) ? Results.Redirect(address) : Results.Content("This sign-in link has expired. Return to AI-front and try again.", "text/plain", statusCode: 410));
app.MapGet("/account/poe/callback", async (HttpContext context) =>
{
    var completed = await harness.CompletePoeCallbackAsync(context.Request.Query.ToDictionary(pair => pair.Key, pair => pair.Value.Select(value => value ?? "").ToArray()));
    return Results.Content(completed ? "Sign-in completed. Return to AI-front. You can close this tab." : "Sign-in failed or expired. Return to AI-front and try again.", "text/plain");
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
        if (command.Type is "cancel-sign-in" or "back" or "close" or "select" or "providers") manualAttempts.Clear();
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

record BrowserOpen(string Url);
record BrowserFixture(bool Fail);
record AccountStart(string Provider, string? Account);
record Command(string Type, string? Id, string? Path, string? Text);
record DevelopmentInput(string Mode, string Scenario, string Context, string Guidance, bool Reset);
record DevelopmentState(string Mode, string Scenario, string Context, string Guidance, ChatRequest? LastFixtureRequest);

sealed class Harness : IContextSource
{
    readonly object gate = new();
    readonly string root;
    readonly MemorySettings fixtureSettings = new();
    readonly FileSettings installedSettings;
    readonly string? entryProvider = Environment.GetEnvironmentVariable("AIFRONT_ENTRY_PROVIDER");
    AiFrontViewModel vm;
    bool stopping;
    FixtureService fixture;
    PoeProviderService? poe;
    readonly int port;
    string mode = "fixture", scenario = "success", context = "{\"application\":\"AI-front test app\",\"environment\":\"sandbox\",\"status\":\"ready\"}", guidance = "Give a concise answer using the supplied context.";
    public Harness(string contentRoot, int port)
    {
        this.port = port;
        root = Path.GetFullPath(Path.Combine(contentRoot, "../.."));
        if (entryProvider == "poe") mode = "installed";
        installedSettings = new FileSettings(Environment.GetEnvironmentVariable("AIFRONT_SETTINGS_PATH") ?? Path.Combine(root, entryProvider == "poe" ? ".local/aifront/poe-settings.json" : ".local/aifront/settings.json"));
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
        var descriptors = new[] { ChatGptProviderService.Descriptor, PoeProviderService.Descriptor }.Concat(CliProviderService.Providers).ToArray();
        IProviderService service = fixture;
        if (mode != "fixture")
        {
            var routes = CliProviderService.Providers.ToDictionary(p => p.Id, _ => (IProviderService)cli);
            routes["chatgpt"] = new ChatGptProviderService();
            var clientId = Environment.GetEnvironmentVariable("AIFRONT_POE_CLIENT_ID") ?? "";
            if (string.IsNullOrWhiteSpace(clientId))
            {
                var clientIdPath = Path.Combine(root, ".local/poe-auth/client-id.txt");
                if (File.Exists(clientIdPath)) clientId = File.ReadAllText(clientIdPath).Trim();
            }
            routes["poe"] = poe = new PoeProviderService(new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(3) }, clientId, $"http://localhost:{port}/account/poe/callback");
            service = new CompositeProviderService(routes);
        }
        return new(descriptors, mode == "fixture" ? fixtureSettings : installedSettings, this, service);
    }
    public Task<AccountSignInAttempt?> BeginSignInAsync(string? accountId, string providerId) => vm.BeginSignInAsync(accountId, providerId);
    public Task<bool> CompletePoeCallbackAsync(IReadOnlyDictionary<string, string[]> query) => poe?.CompleteCallbackAsync(query) ?? Task.FromResult(false);
    public bool CompleteFixtureAttempt(string address) => mode == "fixture" && address.StartsWith("/account/fixture/", StringComparison.Ordinal) && fixture.CompleteSignIn(address["/account/fixture/".Length..]);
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
        if (input.Mode is not ("fixture" or "installed") || input.Scenario is not ("success" or "error" or "credits" or "slow" or "invalidsetup" or "rich" or "jsonwrapper" or "jsondata" or "unsafe" or "signinerror" or "signinexpired" or "signinslow" or "modelerror" or "modelsempty" or "modelsfive" or "modelssix") || input.Context == null || input.Guidance == null || input.Context.Length + input.Guidance.Length > 20000) throw new ArgumentException();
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
                if (entryProvider == "poe" && mode == "installed" && current.State.Screen == Screen.Providers)
                {
                    current.SelectProvider("poe");
                    var savedAccount = poe == null ? null : (await poe.ListAccountsAsync("poe")).FirstOrDefault(account => account.Connected);
                    if (savedAccount != null) await current.ContinueAccountAsync(savedAccount.Id);
                }
                break;
            case "select":
                current.SelectProvider(command.Id ?? "");
                break;
            case "configure-provider":
                current.ConfigureProvider();
                break;
            case "change-model":
                await current.ChangeModelAsync();
                break;
            case "choose-model":
                await current.ChooseModelAsync(command.Id ?? "");
                break;
            case "retry-models":
                await current.RetryModelsAsync();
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
sealed class FixtureService(string initialScenario) : IProviderService, IAccountProviderService, IModelProviderService, IChatSession
{
    public bool RequiresModelSelection(string providerId) => providerId == "poe";
    public Task<IReadOnlyList<ProviderModel>> GetModelsAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        if (Scenario == "modelerror") throw new InvalidOperationException();
        if (Scenario is "modelsfive" or "modelssix")
        {
            var count = Scenario == "modelsfive" ? 5 : 6;
            var models = Enumerable.Range(1, count).Select(index => new ProviderModel(
                $"offline-model-{index}",
                index == 6 ? "Offline model with an extraordinarily long descriptive name for narrow layout review" : $"Offline model {index}",
                index == 2 ? null : "Simulated pricing; no charges",
                index == 6 ? string.Concat(Enumerable.Repeat("A long, plain-text model description for checking wrapping at narrow widths. <script>Text is never executable</script> https://example.test/model is provider-supplied text, not an action. ", 10)) : $"Offline model description {index}.",
                index == 6 ? "Example publisher with a very long organization name" : "Example publisher")).ToArray();
            return Task.FromResult<IReadOnlyList<ProviderModel>>(models);
        }
        return Task.FromResult<IReadOnlyList<ProviderModel>>(Scenario == "modelsempty" ? Array.Empty<ProviderModel>() : new[]
        {
            new ProviderModel(Scenario == "credits" ? "offline-model-with-an-extraordinarily-long-provider-and-version-name-for-layout-review" : "offline-model", "Offline model", "Simulated; no charges"),
            new ProviderModel(Scenario == "credits" ? "offline-unknown-price-with-an-extraordinarily-long-provider-and-version-name-for-layout-review" : "offline-unknown-price", "Offline model with unknown price")
        });
    }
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
            if (index < 0) accounts.Add(new(connectionId, Scenario == "credits" ? "Personal subscription account with a long name · owner@example.invalid" : "Demo account " + (accounts.Count + 1), true));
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
    public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(Scenario == "invalidsetup" || config.ProviderId is "chatgpt" or "poe" && !signedIn ? SetupReadiness.NeedsSetup : SetupReadiness.Ready);
    public IChatSession CreateSession(ProviderConfig config) => this;
    public async Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
    {
        LastRequest = request;
        await Task.Delay(350, cancellationToken);
        if (Scenario == "credits")
        {
            onEvent(new(requestId, "error", ErrorCode: ChatErrorCode.InsufficientCredits));
            return;
        }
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
