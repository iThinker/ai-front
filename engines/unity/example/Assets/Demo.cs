using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AIFront.Core;
using IThinker.GameChat;
using UnityEngine;

public sealed class Demo : MonoBehaviour
{
    private int checkpoint = 1;
    private InGameChatPanel panel;
    private void Start()
    {
        panel = gameObject.AddComponent<InGameChatPanel>();
        Application.runInBackground = true;
        gameObject.AddComponent<NativeFlowCheck>();
        var arguments = Environment.GetCommandLineArgs();
        bool direct = arguments.Contains("--aifront-direct-fixture");
        if (direct) Direct = new DirectChatGptFixture();
        bool offline = !direct && !arguments.Contains("--aifront-real") && !arguments.Contains("--aifront-cli-fixture") && !arguments.Contains("--aifront-live");
        panel.Configure("harbor.adventure", () => new AiFrontContext("{\"area\":\"Harbor\",\"checkpoint\":" + checkpoint + "}",
            "Help the player find the lighthouse without spoilers."), direct ? new[] { AIFront.Providers.ChatGpt.ChatGptProviderService.Descriptor } : offline ? DemoProviders.Catalog : null,
            direct ? Direct.CreateService() : offline ? new DemoProviders() : arguments.Contains("--aifront-native-process")
                ? new AIFront.Providers.Cli.CliProviderService(processLauncher: new NativeCliProcessLauncher()) : null,
            (direct || arguments.Contains("--aifront-qa")) ? System.IO.Path.Combine(Application.temporaryCachePath, "aifront-qa-" + Guid.NewGuid().ToString("N") + ".json") : offline ? System.IO.Path.Combine(Application.temporaryCachePath, "aifront-offline-demo.json") : null, "Harbor Adventure");
    }
    public DirectChatGptFixture Direct { get; private set; }
    public void AdvanceCheckpoint() => checkpoint++;
    private void OnGUI()
    {
        if (panel != null && panel.Chat.IsOpen && UnityEngine.Screen.width < 600) return;
        GUI.Label(new Rect(20, 20, 420, 30), "Harbor Adventure — checkpoint " + checkpoint);
        if (GUI.Button(new Rect(20, 55, 180, 36), "Advance checkpoint")) AdvanceCheckpoint();
        GUI.Label(new Rect(20, 100, 280, 60), (Environment.GetCommandLineArgs().Contains("--aifront-real") || Environment.GetCommandLineArgs().Contains("--aifront-live") || Environment.GetCommandLineArgs().Contains("--aifront-cli-fixture"))
            ? "Your providers. No request occurs until Send."
            : "Developer demo: offline simulated providers. No sign-in or inference.");
    }
}

internal sealed class DemoProviders : IProviderService, IModelProviderService, IAccountProviderService
{
    public static readonly IReadOnlyList<ProviderDescriptor> Catalog = new[]
    {
        new ProviderDescriptor("fixture", "Offline provider", "fixture", "Open chat to use simulated responses. No account or external runtime is needed.", Array.Empty<ProviderLink>()),
        new ProviderDescriptor("fixture-account", "Offline account provider", "account", "This saved demo account is simulated. No credentials or browser sign-in are used.", Array.Empty<ProviderLink>(), SetupKind: ProviderSetupKind.Account)
    };
    public ProviderPath ResolvePath(string providerId, string savedPath = null) => new ProviderPath("offline-fixture", ExecutablePathStatus.Found, "Simulated developer fixture");
    public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(SetupReadiness.Ready);
    public Task<ProviderSetupResult> CheckSetupAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(new ProviderSetupResult(SetupReadiness.Ready, ConnectionId: config.ConnectionId ?? "offline-account"));
    public IChatSession CreateSession(ProviderConfig config) => new Session();
    public bool RequiresModelSelection(string providerId) => providerId == "fixture-account";
    public Task<IReadOnlyList<ProviderModel>> GetModelsAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProviderModel>>(
        Enumerable.Range(1, 7).Select(i => new ProviderModel("demo-" + i, "Demo model " + i, "Simulated; no charge", "Offline model metadata for native layout qualification.", "Demo publisher")).ToArray());
    public Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string providerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProviderAccount>>(new[] { new ProviderAccount("offline-account", "Offline account with a realistic long display label", true) });
    public Task<AccountSignInAttempt> BeginSignInAsync(string providerId, string accountId = null, CancellationToken cancellationToken = default) => throw new InvalidOperationException("This offline demonstration supports its saved account only.");
    public Task<ProviderDisconnectResult> DisconnectAsync(string providerId, string accountId = null, CancellationToken cancellationToken = default) => Task.FromResult(new ProviderDisconnectResult());
    private sealed class Session : IChatSession
    {
        public async Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
        {
            await Task.Delay(request.Message.Contains("slow") ? 8000 : 650, cancellationToken);
            if (request.Message.Contains("error")) { onEvent(new ChatEvent(requestId, "error", ErrorCode: ChatErrorCode.ConnectionFailed)); return; }
            onEvent(new ChatEvent(requestId, "completed", "**Harbor guide**\nExplore the harbor for a path to the lighthouse.\n\nI used the current harbor checkpoint supplied automatically by the host."));
        }
        public void Cancel(string requestId) { }
    }
}
