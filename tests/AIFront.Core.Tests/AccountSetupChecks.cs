using AIFront.Core;

static class AccountSetupChecks
{
    public static async Task RunAsync()
    {
        var provider = new ProviderDescriptor("account", "Account", "", "", [], SetupKind: ProviderSetupKind.Account);
        var service = new AccountService();
        var vm = new AiFrontViewModel([provider], new Store(), new Context(), service);
        await vm.OpenAsync();
        vm.SelectProvider("account");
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
        vm.ShowSettings();
        service.PendingDisconnect = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var disconnect = vm.DisconnectAsync();
        vm.ShowProviders();
        vm.SelectProvider("account");
        await vm.BeginSignInAsync();
        service.Complete("second");
        for (var i = 0; i < 100 && vm.State.Screen != Screen.Chat; i++) await Task.Delay(10);
        service.PendingDisconnect.SetResult(new());
        await disconnect;
        Require(service.DisconnectedAccount == "first", "disconnect must target the account selected when it started");
        Require(vm.State.Screen == Screen.Chat && vm.State.ActiveProvider != null, "late disconnect must preserve the replacement connection");
        service.PendingDisconnect = null;
        vm.ShowSettings();
        await vm.DisconnectAsync();
        Require(vm.State.Screen == Screen.Providers && vm.State.ActiveProvider == null, "disconnect must remove active provider");
    }
    static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    sealed class AccountService : IProviderService, IAccountProviderService
    {
        public Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string providerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProviderAccount>>([]);
        TaskCompletionSource<ProviderSetupResult>? pending;
        public TaskCompletionSource<ProviderDisconnectResult>? PendingDisconnect;
        public string? DisconnectedAccount;
        bool connected;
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
        public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(connected ? SetupReadiness.Ready : SetupReadiness.NeedsSetup);
        public IChatSession CreateSession(ProviderConfig config) => new Session();
    }
}
