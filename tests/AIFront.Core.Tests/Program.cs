using AIFront.Core;

#if PORTABLE_LIBRARIES
foreach (var assembly in new[] { typeof(AiFrontViewModel).Assembly, typeof(AIFront.Providers.Cli.CliProviderService).Assembly, typeof(GameChat.Cli.CodexSession).Assembly })
{
    var target = assembly.GetCustomAttributes(typeof(System.Runtime.Versioning.TargetFrameworkAttribute), false)
        .Cast<System.Runtime.Versioning.TargetFrameworkAttribute>().Single().FrameworkName;
    if (target != ".NETStandard,Version=v2.1") throw new Exception("Expected portable library: " + assembly.FullName);
}
#endif


static void Check(bool value, string message) { if (!value) throw new Exception(message); }
var provider = new ProviderDescriptor("demo", "Demo", "demo", "", Array.Empty<ProviderLink>());
var store = new Store();
var context = new Context();
var service = new Service();
var vm = new AiFrontViewModel(new[] { provider }, store, context, service);
await vm.OpenAsync();
Check(vm.State.Screen == Screen.Providers && service.Sessions.Count == 0, "open must not send");
vm.Back();
Check(vm.State.Screen == Screen.Launcher, "back to launcher");
await vm.OpenAsync();
Check(vm.State.Screen == Screen.Providers, "launcher must reopen");
vm.SelectProvider("demo", true);
await vm.ConfirmSetupAsync("path");
Check(vm.State.Screen == Screen.Chat, "setup");
vm.ShowSettings();
vm.ShowProviders();
vm.SelectProvider("demo", true);
Check(vm.State.CandidatePath == "path", "active provider path prefill");
vm.Back();
vm.Back();
vm.Back();
context.Json = "{\"x\":1,\"x\":2}";
await vm.SendAsync("hello");
Check(vm.State.CanRetry && service.Session.Calls == 0, "duplicate context must block");
vm.ShowSettings();
Check(vm.State.Error == null && !vm.State.CanRetry, "chat failure must not appear in Settings");
await vm.RetryAsync();
Check(service.Session.Calls == 0, "retry must be inactive outside Chat");
vm.Back();
Check(vm.State.CanRetry && vm.State.Error != null, "navigation preserves failure");
context.Json = "{\"x\":{\"x\":{\"x\":{\"x\":{\"x\":{\"x\":{\"x\":{\"x\":{\"x\":1}}}}}}}}}";
await vm.RetryAsync();
Check(vm.State.CanRetry && service.Session.Calls == 0, "deep context must block");
context.Json = "{\"x\":\"" + new string('a', 16384) + "\"}";
await vm.RetryAsync();
Check(vm.State.CanRetry && service.Session.Calls == 0, "oversized context must block");
context.Json = "{\"x\":3}";
await vm.RetryAsync();
Check(service.Session.Calls == 1 && service.Session.Last?.Context.Json == context.Json, "retry uses fresh context");
Check(vm.State.Messages.Count(m => m.Role == "user") == 1, "retry duplicates user bubble");
service.Session.Slow = true;
var sameSetupPending = vm.SendAsync("same setup slow");
vm.SetDraft("kept draft");
vm.ShowSettings();
vm.ShowProviders();
vm.SelectProvider("demo");
Check(vm.State.Screen == Screen.Chat && vm.State.IsWaiting && vm.State.Draft == "kept draft" && service.Sessions.Count == 1, "active provider selection must preserve the running request and draft");
vm.ShowSettings();
vm.ShowProviders();
vm.SelectProvider("demo", true);
await vm.ConfirmSetupAsync("~/path");
Check(service.Sessions.Count == 1 && vm.State.IsWaiting, "equivalent displayed setup path must preserve active attempt");
vm.Stop();
await sameSetupPending;
Check(service.Sessions[0].Cancels == 1, "stop must cancel original session");
Check(vm.State.Messages.Any(m => m.Text == "answer") && vm.State.Draft == "kept draft", "same setup must preserve messages and draft");
var pending = vm.SendAsync("slow");
Check(service.Session.Last!.History.Any(t => t.Assistant == "answer"), "same setup must preserve history");
var oldCallback = service.Session.Callback!;
var oldId = service.Session.Id!;
vm.Stop();
oldCallback(new(oldId, "completed", "late"));
await pending;
Check(!vm.State.Messages.Any(m => m.Text == "late"), "late event accepted");
var count = service.Session.Calls;
await vm.OpenAsync();
Check(service.Session.Calls == count, "repeated open sent");
service.Session.Slow = false;
context.Pending = new TaskCompletionSource<ContextSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
var blocked = vm.SendAsync("blocked");
vm.Stop();
context.Pending.SetResult(new("{}"));
await blocked;
Check(service.Session.Calls == count, "stopped capture sent to provider");
context.Pending = null;
vm.ShowSettings();
vm.ShowProviders();
vm.SelectProvider("demo", true);
service.CheckPending = new TaskCompletionSource<SetupReadiness>(TaskCreationOptions.RunContinuationsAsynchronously);
var confirm = vm.ConfirmSetupAsync("other");
vm.Back();
service.CheckPending.SetResult(SetupReadiness.Ready);
await confirm;
Check(store.Value?.Path == "path", "stale confirmation saved");
vm.Close();
var recoveryContext = new Context();
var recovery = new AiFrontViewModel(new[] { provider }, new Store(), recoveryContext, new Service());
await recovery.OpenAsync();
recovery.SelectProvider("demo");
await recovery.ConfirmSetupAsync("path");
recoveryContext.Json = "invalid";
await recovery.SendAsync("preserved request");
var previousFailure = recovery.State.Error;
recovery.SetDraft("preserved draft");
recovery.Close();
recoveryContext.Json = "{}";
await recovery.OpenAsync();
Check(recovery.State.Screen == Screen.Chat && recovery.State.CanRetry && previousFailure != null && recovery.State.Error == previousFailure, "reopening unchanged setup must preserve the failed request and its explanation");
Check(recovery.State.Draft == "preserved draft", "failure recovery must preserve the draft");
recovery.Close();
await SetupChecks.RunAsync();
await CliSetupChecks.RunAsync();
await ProcessPortChecks.RunAsync();
await ContentChecks.RunAsync();
await PortableConformanceChecks.RunAsync();
await AccountSetupChecks.RunAsync();
var diagnosticService = new Service();
var diagnosticVm = new AiFrontViewModel(new[] { provider }, new Store(), new Context(), diagnosticService);
await diagnosticVm.OpenAsync();
diagnosticVm.SelectProvider("demo");
await diagnosticVm.ConfirmSetupAsync("path");
diagnosticService.Session.Slow = true;
foreach (var code in new ChatErrorCode?[] { ChatErrorCode.ModelAccessDenied, ChatErrorCode.AuthenticationRequired, (ChatErrorCode)999, null })
{
    diagnosticService.Session.Finish = new TaskCompletionSource();
    var request = diagnosticVm.SendAsync("preserved question");
    diagnosticService.Session.Callback!(new(diagnosticService.Session.Id!, "error", "secret raw provider body", ErrorCode: code));
    Check(diagnosticVm.State.CanRetry && !diagnosticVm.State.Error!.Contains("secret"), "safe diagnostics preserve explicit retry without leaking provider text");
    if (code == ChatErrorCode.ModelAccessDenied)
        Check(diagnosticVm.State.Error!.Contains("Choose another model") && !diagnosticVm.State.Error.Contains("Reconnect"), "model permissions must not demand sign-in");
    if (code is null || code == (ChatErrorCode)999)
        Check(diagnosticVm.State.Error == "Provider request failed. Check setup or retry.", "unknown diagnostics remain generic");
    diagnosticService.Session.Slow = false;
    diagnosticService.Session.Finish.SetResult();
    await request;
    diagnosticService.Session.Slow = true;
    diagnosticService.Session.Finish = null;
}
diagnosticVm.Close();
await ModelSetupChecks.RunAsync();
Console.WriteLine("AIFront core and CLI setup offline checks passed.");

sealed class Store : ISettingsStore
{
    ProviderConfig? value; public ProviderConfig? Value => value;
    public Task<ProviderConfig?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(value);
    public Task SaveAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        value = config;
        return Task.CompletedTask;
    }
}
sealed class Context : IContextSource
{
    public string Json = "{}"; public string Guidance = ""; public TaskCompletionSource<ContextSnapshot>? Pending;
    public Task<ContextSnapshot> CaptureAsync(CancellationToken cancellationToken = default) => Pending?.Task ?? Task.FromResult(new ContextSnapshot(Json, Guidance));
}
sealed class Service : IProviderService
{
    public List<Session> Sessions = new(); public Session Session => Sessions[0]; public TaskCompletionSource<SetupReadiness>? CheckPending;
    public ProviderPath ResolvePath(string providerId, string? savedPath = null) => new(savedPath == "~/path" ? "path" : savedPath ?? "", ExecutablePathStatus.Saved, "Saved path");
    public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => CheckPending?.Task ?? Task.FromResult(SetupReadiness.Ready);
    public IChatSession CreateSession(ProviderConfig config)
    {
        var session = new Session();
        Sessions.Add(session);
        return session;
    }
}
sealed class Session : IChatSession
{
    public int Calls, Cancels; public bool Slow; public TaskCompletionSource? Finish; public string? Id; public Action<ChatEvent>? Callback; public ChatRequest? Last;
    public async Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
    {
        Calls++;
        Id = requestId;
        Callback = onEvent;
        Last = request;
        if (Slow)
            await (Finish?.Task ?? Task.Delay(Timeout.Infinite, cancellationToken)).WaitAsync(cancellationToken);
        else
            onEvent(new(requestId, "completed", "answer"));
    }
    public void Cancel(string requestId)
    {
        Cancels++;
    }
}
