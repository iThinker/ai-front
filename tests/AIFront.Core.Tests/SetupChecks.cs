using AIFront.Core;

static class SetupChecks
{
    public static async Task RunAsync()
    {
        var provider = new ProviderDescriptor("one", "One", "one", "", Array.Empty<ProviderLink>());
        var store = new SetupStore { Config = new("one", "missing") };
        var service = new SetupService();
        var vm = new AiFrontViewModel(new[] { provider }, store, new EmptyContext(), service);
        await vm.OpenAsync();
        Check(vm.State.Error == "Sign in and try again.", "invalid saved setup must explain why provider selection reopened");
        vm.SelectProvider("one", true);
        Check(vm.State.CandidatePath == "missing" && vm.State.CandidatePathStatus == ExecutablePathStatus.Saved, "invalid saved path must remain repairable");
        await vm.ConfirmSetupAsync("invalid");
        Check(vm.State.Screen == Screen.Setup && vm.State.CandidatePath == "invalid" && vm.State.Error == "Sign in and try again." && store.Saves == 0, "failed manual setup must retain path and actionable error without saving");
        vm.RediscoverCandidatePath();
        Check(vm.State.CandidatePath == "detected" && vm.State.CandidatePathStatus == ExecutablePathStatus.Found && vm.State.Error == null, "explicit rediscovery must replace stale saved path");
        service.Pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirming = vm.ConfirmSetupAsync("detected");
        var checks = service.Checks;
        await vm.ConfirmSetupAsync("duplicate");
        Check(vm.State.IsCheckingSetup && service.Checks == checks, "setup check must expose progress and ignore duplicate confirmation");
        service.Pending.SetResult(new(SetupReadiness.UnknownAuth));
        await confirming;
        Check(!vm.State.IsCheckingSetup && vm.State.Screen == Screen.Chat && vm.State.Readiness == SetupReadiness.UnknownAuth && store.Config?.Path == "detected", "unknown authentication must stay explicit after confirmation");
        service.Pending = null;
        vm.ShowSettings();
        vm.ShowProviders();
        vm.SelectProvider("one");
        Check(vm.State.Screen == Screen.Chat && vm.State.Readiness == SetupReadiness.UnknownAuth, "resuming must preserve the active authentication warning");
        await vm.SendAsync("old provider context");
        vm.SetDraft("keep this draft");
        vm.ShowSettings();
        vm.ShowProviders();
        vm.SelectProvider("one", true);
        var sameSetupChecks = service.Checks;
        await vm.ConfirmSetupAsync("~/detected");
        Check(service.Checks == sameSetupChecks, "unchanged executable setup must not recheck authentication");
        Check(store.Config?.Path == "detected" && vm.State.Messages.Count == 2 && vm.State.Draft == "keep this draft", "equivalent displayed path must preserve conversation and draft while saving its canonical path");
        vm.Close();
        store.Config = new("one", "~/detected");
        await vm.OpenAsync();
        Check(vm.State.Messages.Count == 2, "reopening an equivalent saved path must preserve conversation");
        await vm.SendAsync("continued conversation");
        Check(service.LastRequest?.History.Single().User == "old provider context", "equivalent setup must preserve provider history");
        vm.Close();
        store.Config = new("one", "changed");
        await vm.OpenAsync();
        await vm.SendAsync("new setup");
        Check(vm.State.Messages.Count == 2 && service.LastRequest?.History.Count == 0, "changed saved setup must not inherit previous conversation");
        vm.Close();
        store.Config = new("one", "missing");
        await vm.OpenAsync();
        Check(vm.State.Screen == Screen.Providers && vm.State.Messages.Count == 0, "invalid reopened setup must clear previous conversation");
        vm.Close();
    }

    static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }

    sealed class SetupStore : ISettingsStore
    {
        public ProviderConfig? Config;
        public int Saves;
        public Task<ProviderConfig?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Config);
        public Task SaveAsync(ProviderConfig config, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Config = config;
            Saves++;
            return Task.CompletedTask;
        }
    }

    sealed class EmptyContext : IContextSource
    {
        public Task<ContextSnapshot> CaptureAsync(CancellationToken cancellationToken = default) => Task.FromResult(new ContextSnapshot("{}"));
    }

    sealed class SetupService : IProviderService, IChatSession
    {
        public int Checks;
        public TaskCompletionSource<ProviderSetupResult>? Pending;
        public ChatRequest? LastRequest;
        public ProviderPath ResolvePath(string providerId, string? savedPath = null) => savedPath == null
            ? new("detected", ExecutablePathStatus.Found, "PATH")
            : new(savedPath == "~/detected" ? "detected" : savedPath, ExecutablePathStatus.Saved, "Saved path");
        public async Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => (await CheckSetupAsync(config, cancellationToken)).Readiness;
        public Task<ProviderSetupResult> CheckSetupAsync(ProviderConfig config, CancellationToken cancellationToken = default)
        {
            Checks++;
            return Pending?.Task ?? Task.FromResult(config.Path is "missing" or "invalid"
                ? new ProviderSetupResult(SetupReadiness.NeedsSetup, "Sign in and try again.")
                : new ProviderSetupResult(SetupReadiness.Ready));
        }
        public IChatSession CreateSession(ProviderConfig config) => this;
        public Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            onEvent(new(requestId, "completed", "answer"));
            return Task.CompletedTask;
        }
        public void Cancel(string requestId) { }
    }
}
