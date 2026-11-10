using System.Text.Json;
using System.Text.Json.Serialization;
using AIFront.Core;
using AIFront.Providers.Cli;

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
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/state", () => Results.Ok(ResponsePresentation.State(harness.State)));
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
    AiFrontViewModel Create() => new(CliProviderService.Providers, mode == "fixture" ? fixtureSettings : installedSettings, this, mode == "fixture" ? fixture : new CliProviderService(new Dictionary<string, string>
    {
        ["codex"] = CodexHostPath(),
        ["antigravity"] = Path.Combine(root, ".local/tools/antigravity/agy"),
        ["copilot"] = Path.Combine(root, ".local/tools/copilot/bin/copilot"),
        ["claude"] = Path.Combine(root, ".local/tools/claude-inspect/claude")
    }));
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
        if (input.Mode is not ("fixture" or "installed") || input.Scenario is not ("success" or "error" or "slow" or "invalidsetup" or "rich" or "jsonwrapper" or "jsondata" or "unsafe") || input.Context == null || input.Guidance == null || input.Context.Length + input.Guidance.Length > 20000) throw new ArgumentException();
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
            case "discover":
                current.RediscoverCandidatePath();
                break;
            case "confirm":
                await current.ConfirmSetupAsync(command.Path ?? "");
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
    public async Task<ProviderConfig?> LoadAsync(CancellationToken cancellationToken = default) => File.Exists(path) ? JsonSerializer.Deserialize<ProviderConfig>(await File.ReadAllTextAsync(path, cancellationToken)) : null;
    public async Task SaveAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(config), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temp, path, true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
sealed class FixtureService(string initialScenario) : IProviderService, IChatSession
{
    int attempts;
    public string Scenario { get; set; } = initialScenario;
    public ChatRequest? LastRequest { get; private set; }
    public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(Scenario == "invalidsetup" ? SetupReadiness.NeedsSetup : SetupReadiness.Ready);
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
