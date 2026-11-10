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
        service.Complete();
        for (var i = 0; i < 100 && vm.State.Screen != Screen.Chat; i++) await Task.Delay(10);
        Require(vm.State.Screen == Screen.Chat, "successful account setup must reach chat");
        vm.ShowSettings();
        await vm.DisconnectAsync();
        Require(vm.State.Screen == Screen.Providers && vm.State.ActiveProvider == null, "disconnect must remove active provider");
    }
    static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    sealed class AccountService : IProviderService, IAccountProviderService
    {
        public Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string providerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProviderAccount>>([]);
        TaskCompletionSource<ProviderSetupResult>? pending;
        bool connected;
        public Task<AccountSignInAttempt> BeginSignInAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default)
        {
            pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
            return Task.FromResult(new AccountSignInAttempt("https://example.com/", pending.Task, () => { }));
        }
        public void Complete() { connected = true; pending!.TrySetResult(new(SetupReadiness.Ready)); }
        public Task<ProviderDisconnectResult> DisconnectAsync(string providerId, string? accountId = null, CancellationToken cancellationToken = default) { connected = false; return Task.FromResult(new ProviderDisconnectResult()); }
        public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(connected ? SetupReadiness.Ready : SetupReadiness.NeedsSetup);
        public IChatSession CreateSession(ProviderConfig config) => new Session();
    }
}
