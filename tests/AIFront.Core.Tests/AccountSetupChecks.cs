using AIFront.Core;

static class AccountSetupChecks
{
    public static async Task RunAsync()
    {
        var provider = new ProviderDescriptor("account", "Account", "", "", [], SetupKind: ProviderSetupKind.Account);
        var service = new AccountService();
        var executable = new ProviderDescriptor("client", "Client", "", "", []);
        var vm = new AiFrontViewModel([provider, executable], new Store(), new Context(), service);
        await vm.OpenAsync();
        vm.SelectProvider("account", true);
        Require(await vm.BeginSignInAsync(expectedProviderId: "other") == null && !vm.State.IsCheckingSetup, "stale provider launch must not start sign-in");
        var first = await vm.BeginSignInAsync();
        Require(first != null && vm.State.IsCheckingSetup, "account setup must expose waiting state");
        vm.CancelSignIn();
        service.Complete();
        await Task.Delay(20);
        Require(vm.State.Screen == Screen.Setup && !vm.State.IsCheckingSetup, "cancelled completion must not connect");
        await vm.BeginSignInAsync();
        service.Complete("first");
        for (var i = 0; i < 100 && vm.State.Screen != Screen.Chat; i++) await Task.Delay(10);
        Require(vm.State.Screen == Screen.Chat, "successful account setup must reach chat");
        await vm.SendAsync("kept history");
        vm.SetDraft("kept draft");
        var checks = service.Checks;
        var sessions = service.Sessions;
        vm.ShowSettings();
        vm.ShowProviders();
        vm.SelectProvider("account");
        Require(vm.State.Screen == Screen.Chat && vm.State.Messages.Count == 2 && vm.State.Draft == "kept draft", "active provider selection must resume conversation and draft");
        Require(service.Checks == checks && service.Sessions == sessions && vm.State.Readiness == SetupReadiness.Ready, "active selection must preserve connection and readiness without checks");
        vm.ShowSettings();
        vm.ShowProviders();
        vm.SelectProvider("client");
        var accountLists = service.AccountLists;
        vm.ShowProviders();
        vm.SelectProvider("account");
        vm.ShowSettings();
        Require(vm.State.ActiveAccountLabel == "First account", "browsing another provider must preserve the active account label in settings");
        Require(service.Checks == checks && service.Sessions == sessions && service.AccountLists == accountLists, "resuming after browsing must reuse the session without provider calls");
        Require(vm.State.Messages.Count == 2 && vm.State.Draft == "kept draft", "browsing another provider must preserve conversation and draft");
        vm.ConfigureProvider();
        await vm.ContinueAccountAsync("first");
        Require(vm.State.Screen == Screen.Chat && service.Checks == checks && service.Sessions == sessions, "active account continue must reuse the current session without checks");
        vm.ShowSettings();
        service.PendingDisconnect = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var disconnect = vm.DisconnectAsync();
        vm.ShowProviders();
        vm.SelectProvider("account", true);
        await vm.BeginSignInAsync();
        service.Complete("second");
        for (var i = 0; i < 100 && vm.State.Screen != Screen.Chat; i++) await Task.Delay(10);
        service.PendingDisconnect.SetResult(new());
        await disconnect;
        Require(service.DisconnectedAccount == "first", "disconnect must target the account selected when it started");
        Require(vm.State.Screen == Screen.Chat && vm.State.ActiveProvider != null, "late disconnect must preserve the replacement connection");
        service.PendingDisconnect = new(TaskCreationOptions.RunContinuationsAsynchronously);
        service.PendingDisconnect.SetException(new InvalidOperationException());
        vm.ShowSettings();
        await vm.DisconnectAsync();
        Require(vm.State.Error == "Could not disconnect. Try again." && !vm.State.CanRetry, "disconnect failure belongs to Settings without chat retry");
        vm.Back();
        Require(vm.State.Error == null, "disconnect failure must not leak into Chat");
        service.PendingDisconnect = null;
        vm.ShowSettings();
        vm.ConfigureProvider();
        await vm.BeginSignInAsync();
        service.Complete("first");
        for (var i = 0; i < 100 && vm.State.Screen != Screen.Chat; i++) await Task.Delay(10);
        vm.ShowSettings();
        Require(vm.State.Error == null, "a newly connected account must clear the old disconnect failure");
        await vm.DisconnectAsync();
        Require(vm.State.Screen == Screen.Providers && vm.State.ActiveProvider == null, "disconnect must remove active provider");
    }
    static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    sealed class AccountService : IProviderService, IAccountProviderService
    {
        public Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string providerId, CancellationToken cancellationToken = default)
        {
            AccountLists++;
            return Task.FromResult<IReadOnlyList<ProviderAccount>>([new("first", "First account", connected), new("second", "Second account", connected)]);
        }
        TaskCompletionSource<ProviderSetupResult>? pending;
        public TaskCompletionSource<ProviderDisconnectResult>? PendingDisconnect;
        public string? DisconnectedAccount;
        bool connected;
        public int Checks, Sessions, AccountLists;
        public Task<AccountSignInAttempt> BeginSignInAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default)
        {
            pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
            return Task.FromResult(new AccountSignInAttempt("https://example.com/", pending.Task, () => { }));
        }
        public void Complete(string? accountId = null) { connected = true; pending!.TrySetResult(new(SetupReadiness.Ready, ConnectionId: accountId)); }
        public Task<ProviderDisconnectResult> DisconnectAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default)
        {
            connected = false;
            DisconnectedAccount = accountId;
            return PendingDisconnect?.Task ?? Task.FromResult(new ProviderDisconnectResult());
        }
        public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default)
        {
            Checks++;
            return Task.FromResult(connected ? SetupReadiness.Ready : SetupReadiness.NeedsSetup);
        }
        public IChatSession CreateSession(ProviderConfig config)
        {
            Sessions++;
            return new Session();
        }
    }
}
