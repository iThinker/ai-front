# AI-front for Unity

Native UI Toolkit screens use the same portable AI-front controller, content normalizer and installed-provider adapters as the reference app. No AI-front server, browser frontend, companion executable or separately installed .NET runtime is required. Provider clients remain optional route-specific dependencies. On macOS, ChatGPT is the preferred direct provider: browser sign-in uses the user’s eligible plan with protected app-specific credentials. Codex and Copilot CLI routes remain available on Mono; Codex remains available on macOS IL2CPP. Saved CLI configurations continue to resume. Provider entitlement, workload and each embedding app’s distribution eligibility remain separate gates. Poe is not included.

## Build and integrate

From the repository root run `scripts/stage-unity-libraries.sh`, then copy the staged DLLs from `.local/unity-aifront-libraries/` into `Runtime/Plugins/` in this package. The staged assemblies target .NET Standard 2.1 and execute inside Unity. Add this local package through Unity Package Manager. Unity 6000.6.8f1 is the current qualification target; other engines/platforms need their own evidence. A Git checkout is source-only and must be staged before import. Run `python3 engines/unity/export-package.py` to produce `.local/unity-package/aifront-unity.tgz` containing the compatible managed libraries, native macOS library, source and dependency licenses. It contains no AI-front executable or separately installed runtime.

macOS Mono uses the managed process backend. macOS IL2CPP uses the bundled native process library and exposes ChatGPT and Codex; provider protocol, isolation flags and content normalization remain shared. No helper executable is launched beyond the official provider CLI itself. The native library builds universal arm64/x86_64; arm64 is qualified here and x86_64 remains unverified. Windows IL2CPP stays explicitly unavailable until it has a qualified native transport. Direct ChatGPT is exposed only on the macOS native target; other targets require their own callback, storage and runtime qualification.

For source builds on macOS, also run `engines/unity/native/build.sh` before importing/building an IL2CPP player. This compiles the normal Unity native library with Xcode command-line tools and ad-hoc signs it for local testing. The export helper does this automatically on macOS. Distribution signing/notarization and provider/application permissions remain separate.

Choose **GameObject → Game Chat → In-Game Chat**, or add `InGameChatPanel` in code:

```csharp
var panel = gameObject.AddComponent<InGameChatPanel>();
panel.Configure("my.application", () => new AiFrontContext(
    "{\"area\":\"Harbor\"}", "Help without spoilers."));
```

The host ID selects the nonsecret settings file and namespaces protected ChatGPT registrations. Use a stable ID unique to the embedding application, never a shared plugin ID. The browser registration identifies `Application.productName`; pass the optional `applicationName` argument if the actual host display name differs. An unconfigured component uses `Application.identifier` and `Application.productName`. Supply a fresh bounded read-only snapshot on the main thread; the controller captures automatically on open and every send/retry. JSON is a transport format, never a player review/approval step. Keep combined context/guidance within 16 KiB and never include credentials. Capture failure prevents sending stale context.

Choose ChatGPT → **Continue with ChatGPT** to connect in the system browser. The app requests plan usage separately from identity; no inference occurs during setup. **Settings → Change account** offers saved-account **Open chat**, **Reconnect**, and **Use another account**. **Manage usage** opens the provider’s limits page. **Disconnect account** removes local tokens and reports unconfirmed remote revocation; registration metadata remains for reconnect. Closing/disabling cancels pending sign-in and owned work. Credentials and opaque authorization URLs stay out of view state and frontend settings.

`Configure` also accepts provider descriptors, an `IProviderService` and an optional settings path. An adapter may implement the shared account/model interfaces. Providers own approved authentication; no API-key entry or billable fallback is provided. Only qualified adapters belong in a production catalog. Fixtures in the example are development evidence, not provider support.

The native flow includes provider selection, setup/client discovery, chat, Stop, inline Retry, Settings, account/model capability presentation, model search above five entries, keyboard Enter/Shift+Enter and Escape, and preserved unsent drafts. Replies display the shared canonical plain-text fallback with rich text disabled. External HTTP(S) links open through Unity's native browser launcher. Closing/disabling stops active work and capture. Hosts decide their own pause/input policy.

## Example and verification

[Example](../example/README.md) starts with simulated providers and no network inference. EditMode and PlayMode tests cover the native package; standalone Mono/IL2CPP require actual player qualification. See repository progress for current results and remaining limits. Desktop process APIs, OS/browser handoff, international IME, screen readers and clean-machine distribution must be qualified per target. Runtime-created panels currently use Unity's basic text segmentation; full international text/IME and assistive-technology behavior remain native qualification work.

`GameChatLauncher`, its companion bridge and configuration remain historical compatibility examples. They are not the default AI-front implementation and their external companion/review flow is superseded by `InGameChatPanel`.
