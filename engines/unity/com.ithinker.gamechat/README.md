# AI-front for Unity

Native UI Toolkit screens use the same portable AI-front controller, content normalizer and installed-provider adapters as the reference app. No AI-front server, browser frontend, companion executable or separately installed .NET runtime is required. Provider clients remain optional route-specific dependencies. The built-in desktop catalog exposes Codex and Copilot; their entitlement, workload and distribution limitations still apply. Direct ChatGPT/Poe account adapters are not included in this Unity build.

## Build and integrate

From the repository root run `scripts/stage-unity-libraries.sh`, then copy the staged DLLs from `.local/unity-aifront-libraries/` into `Runtime/Plugins/` in this package. The staged assemblies target .NET Standard 2.1 and execute inside Unity. Add this local package through Unity Package Manager. Unity 6000.6.8f1 is the current qualification target; other engines/platforms need their own evidence.

Choose **GameObject → Game Chat → In-Game Chat**, or add `InGameChatPanel` in code:

```csharp
var panel = gameObject.AddComponent<InGameChatPanel>();
panel.Configure("my.application", () => new AiFrontContext(
    "{\"area\":\"Harbor\"}", "Help without spoilers."));
```

The host ID selects a nonsecret settings file under Unity's persistent-data directory. Supply a fresh bounded read-only snapshot on the main thread; the controller captures automatically on open and every send/retry. JSON is a transport format, never a player review/approval step. Keep combined context/guidance within 16 KiB and never include credentials. Capture failure prevents sending stale context.

`Configure` also accepts provider descriptors, an `IProviderService` and an optional settings path. An adapter may implement the shared account/model interfaces. Providers own approved authentication; no API-key entry or billable fallback is provided. Only qualified adapters belong in a production catalog. Fixtures in the example are development evidence, not provider support.

The native flow includes provider selection, setup/client discovery, chat, Stop, inline Retry, Settings, account/model capability presentation, model search above five entries, keyboard Enter/Shift+Enter and Escape, and preserved unsent drafts. Replies display the shared canonical plain-text fallback with rich text disabled. External HTTP(S) links open through Unity's native browser launcher. Closing/disabling stops active work and capture. Hosts decide their own pause/input policy.

## Example and verification

[Example](../example/README.md) starts with simulated providers and no network inference. EditMode and PlayMode tests cover the native package; standalone Mono/IL2CPP require actual player qualification. See repository progress for current results and remaining limits. Desktop process APIs, OS/browser handoff, international IME, screen readers and clean-machine distribution must be qualified per target.

`GameChatLauncher`, its companion bridge and configuration remain historical compatibility examples. They are not the default AI-front implementation and their external companion/review flow is superseded by `InGameChatPanel`.
