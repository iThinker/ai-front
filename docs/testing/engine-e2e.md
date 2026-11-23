# Native engine end-to-end qualification

Updated 2026-11-11. Unity and standard Godot now have native implementations of the [AI-front blueprint](../spec/README.md). This document records their test entry points and acceptance boundaries. A build or reference web-app pass alone does not qualify a plugin.

## Architecture under test

Unity runs compatible Core/provider libraries inside Unity; Godot runs its GDScript presenter and provider ports. macOS Unity IL2CPP uses a normal in-process native library for provider process creation, pipes and cancellation because its managed process API is unavailable. UI is native in both engines. There is no browser test-app embed or required AI-front worker/.NET runtime. Optional official provider CLIs retain their own installation and account prerequisites. The live-qualified route is Codex with the user's ChatGPT login; direct ChatGPT/Poe account adapters are not included in these native plugins.

The test examples provide synthetic host state and injectable offline providers. Fixtures exercise account setup and model selection without credentials, inference or a development pane inside chat. Runtime errors, latency and malformed output are test inputs, not production features.

## Acceptance matrix

| Layer | Required journey / observation | Evidence |
| --- | --- | --- |
| Shared/native contract | Context bounds, safe normalization, one terminal event, late-event rejection, explicit retry and completed-history rules | Focused headless tests using the same libraries/ports the engine loads |
| Engine UI | Open → provider selection → setup → chat; send with fresh context; stream/wait; Stop/error/retry; Settings/Back; same-provider resume; close/reopen | Real engine scene, actual native UI events and exact provider-request counts |
| Model selection | Five/six search boundary, name/ID/publisher filtering, details/empty/reload, no autosend, preserved selection/draft | Native fixture journey; optional capability only for routes with model metadata |
| Lifecycle | Main-thread capture, scene destruction, engine quit, provider switch and interrupted client | Owned process/subscription cleanup; no stale context or orphaned attempt |
| Input/layout | Composer focus, Enter/Shift+Enter/Escape, reading history, long model/account labels, complete error and Settings screens | Desktop and narrow screenshots; actual keyboard/pointer checks in a running player |
| Packaging | Import in a clean example; build/export; launch outside the editor; missing-provider recovery | Artifact contains required libraries/addon files and notices; no dependency on repository paths, .NET SDK or an AI-front service |
| Real provider | One short synthetic-context question per engine using existing Codex login | Native UI → official CLI → completed normalized reply identifying the engine/context; no API-key fallback |
| Wider platforms | Repeat process, browser, storage and player checks on each advertised OS/backend/architecture | Native target evidence; emulation and unsupported routes labeled explicitly |

Use isolated nonsecret settings and synthetic data. Never copy authentication files into a test profile, reset unrelated reference-app sessions or send a live request merely by opening UI. Live providers, purchases and distribution decisions require applicable explicit authorization.

## Test execution and artifacts

The [local offline runner](../../scripts/qa_native_engines.py) reuses the existing engine journeys and writes a unique result directory plus JSON summary. It sends no real AI requests and uses isolated test settings. Its current shell fixtures require a POSIX host; Windows has a [separate native handoff](native-windows-evidence.md).

Install `godot` on PATH or pass `--godot` with its executable/app path. Unity
journeys require an explicitly supplied built player. Unity build helpers use
`UNITY_EDITOR`, `--unity-editor`, or `Unity` on PATH. These tools must exist even
for a native-runner dry run.

```sh
python3 scripts/qa_native_engines.py --engine godot
python3 scripts/qa_native_engines.py --engine unity --unity-player .local/unity-builds/AIFrontNative-Mono.app
python3 scripts/qa_native_engines.py --engine all --unity-player .local/unity-builds/AIFrontNative-IL2CPP.app
```

Supply `--godot /path/to/godot` when using another installation, and use `--dry-run` to inspect the command list. Unity requires an already built example player; the runner never silently builds a player or selects a live provider. Godot import/contract/process/conformance passed through this runner. The current Unity Mono player then passed both runner journeys in 10.870 seconds; its unique summary is under `.local/test-results/native-runner-unity-final/`. The similarly named historical `GameChatDemo` builds are not the rebuilt native players.

For builds, exports, native ABI tests and windowed checks, use the [Unity qualification commands](../../engines/unity/QUALIFICATION.md), [Unity example](../../engines/unity/example/README.md) and [Godot guide](../../engines/godot/README.md). The Unity exporter produces a ready-to-import UPM tarball containing compatible managed libraries and the native macOS library. The Godot addon ZIP contains production GDScript, editor registration and the Windows wrapper resource. Neither includes a separate AI-front runtime. Example game exports and QA exports remain separate from plugin packages.

Keep results/screenshots under ignored `.local/test-results/`. Re-run changed layers and relevant regressions; do not repeat every provider suite for a view-only change. Live drivers are separate and explicitly gated. Check prior results before deliberately running one again; offline verification never invokes their live flags. The Windows live runner additionally refuses to repeat an existing durable attempt record.

## Observed results

| Target | Offline/native evidence | Live account evidence |
| --- | --- | --- |
| Unity 6000.6.8f1, macOS ARM64, Mono | Editor/PlayMode; standalone desktop/narrow flow; actual CLI protocol, stdin, Stop and component teardown; clean UPM import | One Codex Send returned Harbor/checkpoint 2 after checkpoint changed following open |
| Same Unity, macOS ARM64, IL2CPP | Shared Core/AOT/native UI; native ABI and managed adapter; process-group cleanup; standalone fixture and layout journeys | One separate Codex Send through the native process library returned the same fresh checkpoint |
| Godot 4.7.2 standard, macOS ARM64 | Import, shared conformance, process isolation, native UI/keyboard, clean addon install, actual release/QA exports and desktop/narrow journeys | One exported-player Codex Send identified the Godot example and health 42 after capture initially saw 75 |
| Godot 4.7.2 standard, Windows ARM64 | Native headless UI/conformance and built-in PowerShell process bridge; portable/.NET 8 Core regression; child cleanup | One headless native Godot/Codex Send identified the Windows example and fresh health 42 |

Exactly **four** focused live Sends were made for this engine rebuild. All used existing official Codex ChatGPT logins, synthetic context and no retries, credential copying, API-key fallback or other providers. No new authentication consent or purchase occurred. Detailed revisions, versions and limits are in [Unity qualification](../../engines/unity/QUALIFICATION.md), [Godot's guide](../../engines/godot/README.md) and [Windows evidence](native-windows-evidence.md). Later presentation/setup fixes were checked offline without repeating these requests.

Windows Godot evidence is headless, not a Windows export or visual/input qualification. Windows/Linux Unity players, Windows IL2CPP native execution, native Windows x64 and the macOS x64 slice remain unqualified. Linux, mobile, Web and consoles need their own execution evidence. Engine support for a target does not imply that a desktop CLI or credential store works there.

## Manual checks prepared for the owner

1. Import the packaged plugin into a fresh game project using its engine guide, wire the documented context callback and bind one host button to open chat. Verify the game stays usable while chat is closed and input focus returns on Close.
2. Use the offline example first. Enter a question, try the documented error/slow fixture, navigate Settings/Back and change a model; confirm the draft survives and no duplicate actions or unrelated error banners appear. Check normal/narrow windows and display scaling.
3. For a real installed client, follow the displayed terminal/install/sign-in/location steps. Copy commands for paths with spaces and verify them visually before running. Cancelled or incomplete sign-in must not send a message. Use only an explicitly authorized provider/account for live checks.
4. Exercise a real OS IME, screen reader and the game's controller/input conventions. Automated keyboard events and screenshots do not establish those native behaviors. Review pause/multiplayer policy in the host rather than assuming the plugin can pause every game safely.
5. Before distribution, check a clean user account, signed/notarized release builds, platform-specific process availability, project licensing and each provider's permitted deployment. No marketplace publication or universal platform support is implied by local success.

Manual qualification remains necessary for real OS IMEs, screen readers, controller/touch conventions, clean-user installation, signing/notarization and approved distribution. Automation should prepare exact steps and artifacts, not label those cases passed from screenshots or compilation.
