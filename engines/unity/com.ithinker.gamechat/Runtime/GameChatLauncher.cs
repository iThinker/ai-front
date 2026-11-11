using System;
using System.Collections;
using UnityEngine;

namespace IThinker.GameChat
{
    /// <summary>
    /// Displays the preview launcher and forwards explicitly selected game context to the local
    /// desktop companion. Chat text and provider credentials are never part of this API.
    /// All methods must be called on Unity's main thread.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Chat/Legacy Companion Launcher")]
    public sealed class GameChatLauncher : MonoBehaviour
    {
        private const string UnsupportedStatus = "The companion preview supports desktop only. Use the official website below if this platform permits it.";
        [SerializeField] private string gameId = "example.game";
        [SerializeField] private string displayName = "My Game";
        [SerializeField, TextArea(3, 8)] private string guidance = "";
        [SerializeField] private GameChatProvider[] allowedProviders =
            { GameChatProvider.ChatGpt, GameChatProvider.Claude };
        [SerializeField] private string locale = "en";
        [SerializeField] private GameChatPlacement placement = GameChatPlacement.BottomRight;
        [SerializeField] private Vector2 size = new Vector2(360, 340);

        private readonly GameChatBridge bridge = new GameChatBridge();
        private GameChatPayload payload;
        private IGameStateProvider stateProvider;
        private GameChatProvider? pendingOpen;
        private int revision;
        private int synchronizedRevision = -1;
        private bool processing;
        private Vector2 scroll;
        private GUIStyle bodyStyle;

        /// <summary>Whether the launcher's provider chooser is visible.</summary>
        public bool IsVisible { get; private set; }

        /// <summary>The currently selected provider, always constrained by the configured allowlist.</summary>
        public GameChatProvider SelectedProvider { get; private set; }

        /// <summary>A user-facing preview status without response bodies or credentials.</summary>
        public string Status { get; private set; } = "Open a separate companion window to chat.";

        /// <summary>
        /// Atomically replaces settings and captures state. Throws ArgumentException for invalid
        /// settings or an oversized snapshot. Exceptions from the state provider propagate to the caller.
        /// Existing settings remain active when validation or capture fails.
        /// </summary>
        public void Configure(GameChatConfiguration configuration, IGameStateProvider gameStateProvider = null)
        {
            var next = GameChatPayload.Create(configuration, gameStateProvider?.CaptureSnapshot());
            payload = next;
            stateProvider = gameStateProvider;
            revision++;
            if (!next.Allows(SelectedProvider))
                SelectedProvider = next.Configuration.AllowedProviders[0];
            if (pendingOpen.HasValue && !next.Allows(pendingOpen.Value))
                pendingOpen = null;
            if (bridge.HasSession) StartWorker();
        }

        /// <summary>
        /// Captures and validates a new snapshot, then updates an existing companion session.
        /// Does not start the companion or send information to an AI provider by itself.
        /// </summary>
        public void RefreshState()
        {
            EnsureConfigured();
            var next = GameChatPayload.Create(payload.Configuration, stateProvider?.CaptureSnapshot());
            payload = next;
            revision++;
            if (bridge.HasSession) StartWorker();
        }

        /// <summary>Shows the launcher's provider chooser without opening an external window.</summary>
        public void Show() => IsVisible = true;

        /// <summary>Hides the chooser while retaining the small AI Chat button.</summary>
        public void Hide() => IsVisible = false;

        /// <summary>Refreshes state and requests the companion UI for the selected provider.</summary>
        public void OpenChat() => OpenChat(SelectedProvider);

        /// <summary>
        /// Refreshes state and requests the companion UI for an allowed provider. Only desktop
        /// targets support the preview bridge. This never silently opens a provider website.
        /// </summary>
        public void OpenChat(GameChatProvider provider)
        {
            EnsureConfigured();
            if (!payload.Allows(provider))
                throw new ArgumentException("Provider is not allowed by this game.", nameof(provider));
            SelectedProvider = provider;
            Show();
            if (!GameChatBridge.IsSupported)
            {
                Status = UnsupportedStatus;
                return;
            }
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                Status = "The launcher must be active in Play mode to open the companion.";
                return;
            }
            RefreshState();
            pendingOpen = provider;
            StartWorker();
        }

        private void Awake()
        {
            try
            {
                EnsureConfigured();
                if (!GameChatBridge.IsSupported) Status = UnsupportedStatus;
            }
            catch (ArgumentException)
            {
                Status = "Invalid launcher configuration. Check the component settings.";
            }
        }

        private void EnsureConfigured()
        {
            if (payload != null) return;
            Configure(new GameChatConfiguration
            {
                GameId = gameId,
                DisplayName = displayName,
                Guidance = guidance,
                AllowedProviders = allowedProviders,
                Locale = locale,
                Placement = placement,
                Width = size.x,
                Height = size.y
            });
        }

        private void StartWorker()
        {
            if (processing || !Application.isPlaying || !isActiveAndEnabled || !GameChatBridge.IsSupported)
                return;
            processing = true;
            StartCoroutine(ProcessOperations());
        }

        private IEnumerator ProcessOperations()
        {
            while (pendingOpen.HasValue || (bridge.HasSession && synchronizedRevision != revision))
            {
                if (!bridge.HasSession || synchronizedRevision != revision)
                {
                    Status = "Connecting to the local companion…";
                    var sendingRevision = revision;
                    yield return bridge.Synchronize(payload.Body);
                    if (!bridge.Succeeded)
                    {
                        Status = "Companion unavailable. Start the Game Chat companion on this computer and try again, or open the official website below.";
                        pendingOpen = null;
                        break;
                    }
                    synchronizedRevision = sendingRevision;
                    if (synchronizedRevision != revision) continue;
                }
                if (!pendingOpen.HasValue) break;
                var provider = pendingOpen.Value;
                pendingOpen = null;
                if (!payload.Allows(provider)) continue;
                yield return bridge.Open(provider);
                Status = bridge.Succeeded
                    ? "Companion requested. Continue in its browser window; approve context sharing there."
                    : "Could not open the companion window. Check the companion and try again, or open the official website below.";
            }
            processing = false;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            bridge.Abort();
            bridge.Revoke();
            pendingOpen = null;
            synchronizedRevision = -1;
            processing = false;
        }

        private void OnGUI()
        {
            if (bodyStyle == null)
                bodyStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = false };
            if (payload == null)
            {
                GUI.Label(new Rect(12, 12, 400, 48), Status, bodyStyle);
                return;
            }
            var configuration = payload.Configuration;
            if (!IsVisible)
            {
                if (GUI.Button(AnchoredRect(112, 36, configuration.Placement), "AI Chat")) Show();
                return;
            }

            GUILayout.BeginArea(AnchoredRect(configuration.Width, configuration.Height, configuration.Placement), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("AI Chat · development preview", GUI.skin.box);
            if (GUILayout.Button("Close", GUILayout.Width(56))) Hide();
            GUILayout.EndHorizontal();
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("Chat opens outside the game. The game cannot read your conversation or AI login through this plugin.", bodyStyle);
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            foreach (var provider in configuration.AllowedProviders)
            {
                var label = (SelectedProvider == provider ? "● " : "") + GameChatPayload.ProviderName(provider);
                if (GUILayout.Button(label)) SelectedProvider = provider;
            }
            GUILayout.EndHorizontal();
            if (SelectedProvider != GameChatProvider.ChatGpt)
                GUILayout.Label("This provider supports official-website access only in this preview.", bodyStyle);
            GUILayout.Space(8);
            GUILayout.Label(Status, bodyStyle);
            var previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && !processing && GameChatBridge.IsSupported;
            if (GUILayout.Button("Open companion"))
            {
                try { OpenChat(); }
                catch (Exception)
                {
                    Status = "Game context could not be captured. Ask the game developer to check its state provider.";
                }
            }
            GUI.enabled = previousEnabled;
            GUILayout.Space(8);
            GUILayout.Label("Website fallback uses your browser account. Game guidance and state are not transferred.", bodyStyle);
            if (SelectedProvider == GameChatProvider.ChatGpt || SelectedProvider == GameChatProvider.Claude)
            {
                if (GUILayout.Button("Open official " + GameChatPayload.ProviderName(SelectedProvider) + " website"))
                    Application.OpenURL(GameChatPayload.Website(SelectedProvider));
            }
            else
                GUILayout.Label("Open the companion to choose the official website.", bodyStyle);
            GUILayout.Label("Never paste account tokens or API keys into the game.", bodyStyle);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static Rect AnchoredRect(float width, float height, GameChatPlacement anchor)
        {
            width = Mathf.Min(width, Mathf.Max(1, Screen.width - 24));
            height = Mathf.Min(height, Mathf.Max(1, Screen.height - 24));
            var right = anchor == GameChatPlacement.TopRight || anchor == GameChatPlacement.BottomRight;
            var bottom = anchor == GameChatPlacement.BottomLeft || anchor == GameChatPlacement.BottomRight;
            var x = right ? Screen.width - width - 12 : 12;
            var y = bottom ? Screen.height - height - 12 : 12;
            if (anchor == GameChatPlacement.Center)
            {
                x = (Screen.width - width) / 2;
                y = (Screen.height - height) / 2;
            }
            return new Rect(x, y, width, height);
        }
    }
}
