using AIFront.Core;

static class ModelSetupChecks
{
    public static async Task RunAsync()
    {
        var service = new ModelService();
        var store = new Store();
        var vm = new AiFrontViewModel(new[] { new ProviderDescriptor("models", "Models", "models", "", Array.Empty<ProviderLink>()) }, store, new Context(), service);
        await vm.OpenAsync();
        vm.SelectProvider("models");
        await vm.ConfirmSetupAsync("");
        Check(vm.State.IsChoosingModel && vm.State.Models?.Count == 1 && service.Created == null && store.Value == null, "catalogue must await explicit selection without creating a session or saving");
        await vm.ChooseModelAsync("unknown");
        Check(service.Created == null, "unlisted model must not open chat");
        await vm.ChooseModelAsync("listed");
        Check(vm.State.Screen == Screen.Chat && store.Value?.ModelId == "listed" && service.Created?.ModelId == "listed", "chosen model must bind session and saved settings");
        vm.Close();
        await vm.OpenAsync();
        Check(vm.State.Screen == Screen.Chat && service.ListCalls == 1, "saved model must resume without catalogue round trip");
        await vm.ChangeModelAsync();
        Check(vm.State.IsChoosingModel && vm.State.Screen == Screen.Setup, "active model must be changeable without another sign-in");
        vm.SetDraft("unsent question");
        vm.Back();
        Check(vm.State.Screen == Screen.Chat && vm.State.Draft == "unsent question", "cancelling model selection must return to chat and preserve draft");
        var sessionBefore = service.Created;
        await vm.ChangeModelAsync();
        await vm.ChooseModelAsync("listed");
        Check(vm.State.Screen == Screen.Chat && !vm.State.IsChoosingModel && service.Created == sessionBefore && vm.State.Draft == "unsent question", "choosing current model must resume without replacing session or clearing draft");
        vm.ShowSettings();
        await vm.ChangeModelAsync();
        vm.Back();
        Check(vm.State.Screen == Screen.Settings, "model management Back must return to its Settings origin");
        vm.Close();
        var emptyStore = new Store();
        service.Empty = true;
        var empty = new AiFrontViewModel(new[] { new ProviderDescriptor("models", "Models", "models", "", Array.Empty<ProviderLink>()) }, emptyStore, new Context(), service);
        await empty.OpenAsync();
        empty.SelectProvider("models");
        await empty.ConfirmSetupAsync("");
        Check(empty.State.IsChoosingModel && empty.State.Error != null && emptyStore.Value == null, "empty catalogue must preserve recoverable model setup");
        service.Empty = false;
        await empty.RetryModelsAsync();
        Check(empty.State.Models?.Count == 1 && empty.State.Error == null, "catalogue retry must recover without sign-in");
        empty.Close();
    }
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    sealed class ModelService : IProviderService, IModelProviderService
    {
        public ProviderConfig? Created;
        public int ListCalls;
        public bool Empty;
        public bool RequiresModelSelection(string providerId) => true;
        public Task<IReadOnlyList<ProviderModel>> GetModelsAsync(ProviderConfig config, CancellationToken cancellationToken = default)
        {
            ListCalls++;
            return Task.FromResult<IReadOnlyList<ProviderModel>>(Empty ? Array.Empty<ProviderModel>() : new[] { new ProviderModel("listed", "Listed") });
        }
        public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(SetupReadiness.Ready);
        public IChatSession CreateSession(ProviderConfig config) { Created = config; return new Session(); }
    }
}
