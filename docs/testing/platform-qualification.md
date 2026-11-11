# Platform qualification

## Current AI-front reference

| Target | Evidence | Limits |
| --- | --- | --- |
| macOS ARM64 | Poe/core/desktop suites; 17 browser cases validated across a full run and focused rerun; native default-browser launch visibly reached Firefox. Earlier saved-account, 24 ChatGPT protocol, synthetic Keychain and authorized Codex evidence retained | No agent-initiated Poe inference. Native accessibility and distribution qualification remain open |
| Windows ARM64 | At `5f3ae85`: Poe/core/desktop suites and three focused browser fixtures; native browser launch accepted and local page visited. Earlier full 14-browser/account/DPAPI and three CLI replies retained | OS update prevented visible browser confirmation. Later `61ac0fd`/`7f1037b` fixes have Mac evidence only. Chromium uses x64 emulation; direct-route live inference and native x64 OS are unqualified. See [reference testing](aifront.md) and [Windows guide](windows-vm.md) |
| Windows x64 / Linux | No current native qualification run | Do not infer support from ARM64 Windows or macOS results |
| Mobile / browser-only / consoles | No qualified personal-account execution route in this reference | Requires platform-specific architecture and provider support; desktop CLI behavior is not portable by assumption |

Follow the [platform contract](../spec/platforms.md) and [reference test guide](aifront.md). Build, offline, live-account and release evidence are separate.

## Native Unity/Godot reference frontends

Qualified separately on 2026-11-11; see the [end-to-end guide](engine-e2e.md) for exact commands and per-engine evidence.

| Target | Evidence | Limits |
| --- | --- | --- |
| Unity 6000.6.8f1, macOS ARM64, Mono | Compatible managed libraries, editor/PlayMode, clean UPM import, actual standalone UI/CLI fixtures, native layout/input and one live Codex reply with fresh host context | Windows/Linux players, clean-user installation and release qualification remain separate |
| Same Unity, macOS ARM64, IL2CPP | Core/AOT, in-process native process library, stdin/argv/environment/cancellation tests, actual standalone UI/CLI fixtures and one live Codex reply | x64 native-library slice built but untested; Windows IL2CPP needs its own native process transport |
| Godot 4.7.2 standard, macOS ARM64 | GDScript native controller/provider port, shared conformance, clean addon install, real application exports, desktop/narrow and keyboard journeys, one live Codex reply | Conservative Markdown fallback; native OS IME, assistive technology and release qualification remain open |
| Godot 4.7.2 standard, Windows ARM64 | Native headless controls/conformance, protected PowerShell process bridge, cancellation/environment tests and one live Codex reply | No Windows windowed layout/input, export or native x64 qualification |

No embedded browser test app or extra AI-front .NET runtime is shipped. Direct ChatGPT/Poe native account adapters remain separate work; the live-qualified route is the official Codex CLI with the user's existing ChatGPT login. Provider/distribution permission is not inferred from technical success.

## Historical engine and companion evidence

The following matrix predates AI-front's pivot and applies only to the legacy integrations.

Record source revision, artifact SHA-256, Unity/editor and player versions, OS version, CPU, graphics backend, date, tester and evidence links for each run. An empty or pending cell is not a pass. Re-run on the signed release artifact and supported clean machines before making platform claims.

| Target | Automated evidence | Manual release qualification |
| --- | --- | --- |
| macOS arm64 | Local unsigned companion health/assets smoke; Unity 6000.6.8f1 Mono and IL2CPP players built; both stayed alive for eight-second headless launches. Both startup logs had no error or exception lines. | Pending: clean install, signing/notarization, Unity player Mono and IL2CPP, browser/account flow, lifecycle and accessibility |
| macOS x64 | Pending | Pending: native build, signed install and full player/account matrix |
| Windows x64/arm64 | Pending | Pending: native build, signature/reputation prompts, install/uninstall, firewall, player and account matrix |
| Linux x64/arm64 | Pending | Pending: native build on supported baseline, clean distributions, browser launch, install/uninstall and player/account matrix |
| Android/iOS | Pending; desktop loopback/process model is not established | Android and iOS modules absent locally. Pending architecture and device feasibility, store rules, lifecycle, keyboard/IME, account and network testing |
| Web | Unity 6000.6.8f1 WebGL player rebuilt and loaded in headless Chromium; bridge unsupported. Desktop process/loopback model is not established | Pending architecture, browser security and account feasibility; no support claim |
| Consoles | Pending; desktop process/loopback model is not established | Pending platform-holder approval, architecture and device testing; no support claim |

For every supported desktop build, exercise editor and standalone player, supported Unity versions, Mono and IL2CPP where applicable, launch/close/relaunch, occupied port, missing companion, multiple sessions, offline and reconnect. Verify controller, screen reader, focus and keyboard navigation, high DPI/scaling, text selection, international IME composition, long text and localization on actual devices. Record failures and accessibility limitations; desktop smoke alone does not qualify these scenarios. Use [account flows](account-flows.md) for provider-specific checks.

The optional [offline Python workflow](../../.github/workflows/qualify.yml) is manual-dispatch only and has not been run. The owner must assess repository visibility and available GitHub Actions minutes before dispatch. It does not test Unity players or live providers.

## Render pipelines

| Pipeline | Evidence | Remaining qualification |
| --- | --- | --- |
| Built-in | Demo compiled for macOS Mono, macOS IL2CPP and WebGL; WebGL loader ran in Chromium. | Actual visual and interactive player checks remain pending. |
| URP 17.6.0 | Unity 6000.6.8f1 imported URP and compiled the Game Chat package in a separate project; the launcher was instantiated in the editor. | Configure and run URP in a player; inspect visuals and interactions. |
| HDRP | Not tested. | Import, compile, configure and run on a supported target. |

Final local player artifact hashes and source-snapshot details are recorded in `.local/test-results/qualification.json`. The builds are unsigned development evidence; the builder reuses the demo scene when present. A synthetic disposable Keychain record passed set/read/delete checks on macOS; real credentials and permission prompts remain manual.
