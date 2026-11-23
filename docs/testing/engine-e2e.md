# Native engine end-to-end qualification

Updated 2026-11-22. Unity and standard Godot implement the [AI-front blueprint](../spec/README.md), now including independently implemented direct ChatGPT on macOS. This document records test entry points and acceptance boundaries. A build or reference web-app pass alone does not qualify a plugin.

## Architecture under test

Unity runs compatible Core/provider libraries inside Unity; Godot runs its GDScript presenter and provider ports. Direct ChatGPT uses browser PKCE/OIDC and HTTPS Responses inside each engine; Godot adds an in-process Keychain/lock library. Existing CLI connections remain available. macOS Unity IL2CPP uses an in-process process library for its optional CLI route. There is no browser test-app embed or required AI-front worker/.NET runtime. Direct ChatGPT has offline/native qualification only; historical live results below concern Codex. Poe is not included in native plugins.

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

On macOS, this runner automatically uses the [quiet Godot launcher](../../scripts/godot-test/README.md). Every test first verifies an in-process fatal-signal guard; crashes become logged nonzero exits rather than macOS unexpected-quit dialogs. The original engine and system CrashReporter settings remain unchanged. Use this launcher for direct editor/exported-player commands too. The guard is not included in distributed plugins or games.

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

For builds, exports, native ABI tests and windowed checks, use the [Unity qualification commands](../../engines/unity/QUALIFICATION.md), [Unity example](../../engines/unity/example/README.md) and [Godot guide](../../engines/godot/README.md). The Unity exporter produces a ready-to-import UPM tarball containing compatible managed libraries and the native macOS library. The macOS Godot addon ZIP contains production GDScript, editor registration, the Keychain bridge and the Windows CLI wrapper resource. Neither includes a separate AI-front runtime. Example game exports and QA exports remain separate from plugin packages.

Keep results/screenshots under ignored `.local/test-results/`. Re-run changed layers and relevant regressions; do not repeat every provider suite for a view-only change. Live drivers are separate and explicitly gated. Check prior results before deliberately running one again; offline verification never invokes their live flags. The Windows live runner additionally refuses to repeat an existing durable attempt record.

## Direct ChatGPT evidence — 2026-11-22

- **Shared adapter:** 54 offline cases cover registration/identity/grant boundaries, rotating-refresh cancellation, aged pending identities, omitted versus revoked scopes, explicit reconsent, typed recovery and terminal streaming. Core/CLI checks pass. Native reuse targets .NET Standard 2.1; the reference app retains .NET 8.
- **Unity macOS ARM64:** clean package EditMode (17) and PlayMode (one journey), actual Mono/IL2CPP direct-provider journeys, synthetic signed browser/loopback authorization, isolated Keychain and native keyboard/320px flows passed. Each full direct journey makes five synthetic inference requests and two cancellations; saved-account reuse makes none. A focused native consent-query check makes no browser/token/inference call. Final package hashes distinguish the later platform-independent scope-parsing fix from the earlier native runs. [Qualification](../../engines/unity/QUALIFICATION.md).
- **Godot macOS ARM64:** native protocol, actual HTTPClient incremental stream/cancel, scene teardown, isolated Keychain/provider seam, existing contracts and desktop/320px account journeys passed. Fresh addon import, release/QA export and actual QA-player checks passed. Per journey: protocol two, stream three, UI one, teardown/storage zero synthetic inference requests. The internal storage class stays out of editor class browsing after exposed-class fresh imports crashed. [Evidence](../../engines/godot/README.md).

All new provider traffic is synthetic. Real OpenAI consent, entitlement, TLS/provider interaction, live terminal success and service permission remain separate. Cross-platform credential/browser/export and clean-user checks are not implied. Godot's current packaged native store is macOS-specific; omit its optional native folder for other-platform CLI use until a backend is qualified.

## Earlier CLI results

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
3. For direct ChatGPT, choose **ChatGPT → Continue with ChatGPT**, review the actual host registration and plan-use permission in the system browser, then return and send one synthetic question only with explicit account-test authorization. Check saved-account resume, Manage usage and disconnect. For CLI routes, follow their separate installation/sign-in instructions. Cancelled or incomplete sign-in must not send a message.
4. Exercise a real OS IME, screen reader and the game's controller/input conventions. Automated keyboard events and screenshots do not establish those native behaviors. Review pause/multiplayer policy in the host rather than assuming the plugin can pause every game safely.
5. Before distribution, check a clean user account, signed/notarized release builds, platform-specific process availability, project licensing and each provider's permitted deployment. No marketplace publication or universal platform support is implied by local success.

Manual qualification remains necessary for real OS IMEs, screen readers, controller/touch conventions, clean-user installation, signing/notarization and approved distribution. Automation should prepare exact steps and artifacts, not label those cases passed from screenshots or compilation.
