# Game Chat for Unity

> Legacy experiment. This predates the [AI-front specification](../../../docs/spec/README.md); rebuild the integration from that spec after the test app validates it.

## Installation

In Unity Package Manager, install from disk by selecting [package.json](package.json), or install from Git URL using `https://github.com/iThinker/game_chat_plugin.git?path=/engines/unity/com.ithinker.gamechat` when the repository is accessible.

## In-game chat

Choose **GameObject → Game Chat → In-Game Chat** to add an in-game panel. Inject an `IProviderSession` with `SetSession`; no production provider or authentication implementation is included, so the panel remains unavailable until a session is supplied. The [demo](../example/README.md) uses an offline fixture only.

Subscribe to `panel.Chat.SnapshotRequested` to call `ReplaceContext` with a JSON object or array for initial preview and before each consented send; update it on state changes only while consent is active. After revocation, use Review context to capture a new preview. The panel attaches context and `Guidance` only after player consent. Value-only updates retain consent; changed field types, structure, guidance, or invalid JSON revoke it. Scope changes, invalid snapshots, consent changes, closing, disabling, and session changes cancel active requests and reject stale events. Value-only updates apply to the next request without interrupting a reply. Calls on `InGameChat` must run on Unity’s main thread. The chat controller queues provider callbacks onto that thread; custom integrations must call `Update()` on the main thread. No screenshots are captured.

## Legacy companion prototype

The following describes the separate, older companion prototype. It is not needed for the in-game panel.

A Unity 6 **desktop development preview**. The package adds an in-game launcher for a separate local companion. The companion owns chat UI and provider login. The launcher never receives chat messages, provider account identifiers, or provider tokens. There is no hosted Game Chat backend.

ChatGPT account integration requires eligible provider access. Claude, Gemini, Grok and DeepSeek currently use official-website fallbacks; they do not receive game context. Muse is unavailable pending provider clarification. A website launch is not integrated chat.

## Install and launch

1. In Unity's Package Manager, choose **Install package from disk** and select this package's [package.json](package.json).
2. Choose **GameObject → Game Chat → Legacy Companion Launcher (Prototype)**.
3. Set the game identifier, name, guidance, and allowed providers in the Inspector.
4. Start the repository's local companion, enter Play mode, and select **AI Chat → Open companion**.

If the companion is unavailable, the launcher explains how to retry and offers an explicit official-website button. Website fallback does not transfer guidance or state. The companion's installation and execution instructions are in the [companion README](../../../companion/README.md).

The preview launcher uses Unity IMGUI and has English labels. It provides configurable placement and dimensions, but is not a shipping game overlay. Controller navigation, screen-reader access, localization, and native overlay integration require further work. The companion opens in the system browser; launcher dimensions do not resize that window.

## Public API

```csharp
using IThinker.GameChat;

var launcher = gameObject.AddComponent<GameChatLauncher>();
launcher.Configure(new GameChatConfiguration
{
    GameId = "studio.adventure",
    DisplayName = "Adventure",
    Guidance = "Explain mechanics. Ask before giving story spoilers.",
    AllowedProviders = new[] { GameChatProvider.ChatGpt, GameChatProvider.Claude },
    Locale = "en",
    Placement = GameChatPlacement.BottomRight,
    Width = 360,
    Height = 340
});
launcher.Show();
```

`Configure(configuration, stateProvider)` copies settings, captures optional state, and validates the whole replacement before applying it. Mutating the supplied configuration afterward has no effect. Invalid input throws `ArgumentException`; state-provider exceptions propagate without replacing the active settings. Call all launcher methods on Unity's main thread.

Implement `IGameStateProvider.CaptureSnapshot()` to return an `IReadOnlyDictionary<string, string>` containing only the context a player may share. The package captures state on configuration, `RefreshState()`, and `OpenChat()`. No background polling or arbitrary tool execution occurs. Use `RefreshState()` at meaningful gameplay boundaries if an existing companion session needs updated context. Player consent to provider sharing is handled by the companion.

`OpenChat()` opens the selected provider; `OpenChat(GameChatProvider)` selects an allowed provider and requests the companion window. Unsupported platforms show an unavailable message. `Show()` and `Hide()` control the provider chooser. `SelectedProvider`, `IsVisible`, and `Status` are read-only presentation properties. Disabling the component cancels outstanding requests and attempts to revoke its local game session.

Limits: game ID and display name 128 characters; guidance 16,384; locale 35; one to five unique available providers; at most 32 state entries; state keys 64 and values 2,048 characters; complete encoded request 64 KiB. Game ID, display name, locale, and state keys must not be blank. Dimensions must be finite, width 280–4,096 and height 260–4,096 pixels; the launcher clamps rendering to the screen. C# character limits count UTF-16 code units.

Import **Minimal integration** from this package's Samples tab for a concrete state provider.

## Platforms and privacy

The local bridge is enabled for Unity Editor and desktop standalone builds only. Other targets retain the launcher and manual website fallback where their platform permits opening URLs. Windows, Linux, mobile, Web, consoles, IL2CPP, and production player packaging need separate qualification. Do not advertise this preview as supporting every Unity target.

The bridge contacts only `http://127.0.0.1:47653`, rejects redirects, uses a five-second timeout, and keeps its game-write capability private. That capability can update the game's context, not read provider credentials or transcripts. Provider traffic stays in the companion. This boundary does not protect against hostile same-user software, a debugger, or a compromised operating system.

Unity player builds must permit the loopback HTTP connection. If the target blocks it, the launcher falls back to its unavailable state; do not weaken security for remote HTTP endpoints. Keep game context small and omit account identifiers, secrets, hidden multiplayer information, and personal data.
