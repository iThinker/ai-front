# Native Godot AI-front

Godot 4.7 standard builds run this GDScript addon without .NET, an AI-front worker, a web server or a browser pane. The native view/presenter and injectable provider ports implement the [portable blueprint](../../docs/spec/frontend-blueprint.md). Existing installed official provider clients remain optional dependencies of their particular routes.

## Host integration

Copy `addons/game_chat` into your project and enable **AI-front** in Project Settings → Plugins. Add the `GameChat` custom Control to a scene. Set a writable nonsecret `settings_path`, and provide a synchronous main-thread `context_source` callable:

```gdscript
chat.context_source = func():
    return {
        "state": {"level": level, "health": player_health},
        "guidance": "Explain this game's read-only state."
    }
chat.open_chat()
```

`state` must be a JSON-compatible Dictionary; the root must be an object; state plus guidance is bounded to 16 KiB/eight levels. Native typed dictionaries cannot represent duplicate object keys; nested arrays are allowed. Capture occurs on initial setup, reopens and freshly before every explicit send/retry. Invalid capture blocks inference and preserves the question. There is no JSON review or sharing gate. `close_chat()` stops capture and active requests while preserving work for reopening. Freeing the view stops owned processes. The host chooses its own pause policy; the UI and deadline processing continue while the game is paused.

The default provider port is `AIFrontCodexProvider`. To add a separately qualified route, supply `provider_ports: Array[AIFrontProviderPort]` before opening. Ports own provider authentication, transport decoding and setup metadata; the presenter owns navigation, history, bounded context, cancellation and response normalization. Credentials must not enter descriptors, setup files, context or view state. Account ports must implement saved-account/sign-in actions using their approved native flow and protected credential storage; opening a provider website is not an implemented account adapter.

## Codex route

The first real route is the installed official Codex CLI with its existing ChatGPT login, currently exercised on macOS. Set `AIFRONT_CODEX_PATH` or select an absolute executable path. Discovery checks PATH, the standard macOS app bundle and the bounded official Codex plugin app-bundle location. Setup checks version, required isolation flags and exact ChatGPT login mode without inference. API-key/unknown login modes are rejected; model choice remains provider-managed.

Every request rechecks setup and uses the established read-only, ephemeral, ignored-user-config transport flags with shell/tools/hooks/plugins/apps/browser/computer/image execution disabled. Strict ordered event decoding rejects tool events. An allowlisted environment excludes API keys and endpoint overrides. POSIX launches use a fixed shell command with separately passed arguments, isolated 0700 workspace and 0600 UTF-8 prompt input; user messages never become shell code or command-line arguments. Nonblocking pipes prevent game-loop stalls. Completion, Stop, timeout and teardown remove prompt files and stop the owned process tree; startup removes stale owned workspace input. Responses are bounded to 64 KiB, history to 20 turns/64 KiB, displayed messages to 256 KiB and active turns to 120 seconds.

Linux is implemented but unqualified. Windows uses its built-in PowerShell 5 process wrapper with protected input, redirected stdin, allowlisted child environment and taskkill tree cancellation. Windows ARM64 standard Godot 4.7.2 editor import, native fixture journey, shared conformance and native process/environment/cancellation checks passed on 2026-11-11; the separate authorized native headless live result is recorded below; this does not establish windowed/input qualification. Include the addon’s `.ps1` resource in exports. Direct ChatGPT and Poe account routes are not implemented here; there is no website placeholder or billable fallback. Provider-specific permission and downstream distribution gates still apply; see [Codex research](../../docs/providers/codex-cli.md).

The shared native normalizer produces canonical text, declared format and readable plain fallback for every provider. Conservative Markdown fallback handles headings, emphasis, lists, links and code; unsupported tables/math remain readable source. The view renders safe literal plain content. The shared recognized single `response` envelope is extracted for ordinary conversational output; explicit JSON/code requests and arbitrary JSON remain intact. HTML/BBCode are never executed and remote images are not loaded.

## Example and checks

Open this folder in standard Godot. The example provides a game launcher and bounded live game-state callback. `AIFRONT_FIXTURE=success|error|slow|invalidsetup` injects a development-only offline account with six models and realistic metadata; it never authenticates or contacts a provider. The addon itself has no fixture dependency.

```sh
godot --headless --editor --path engines/godot --import --quit
godot --headless --path engines/godot --script res://tests/contract_test.gd
godot --headless --path engines/godot --script res://tests/process_test.gd
godot --headless --path engines/godot --script res://tests/conformance_test.gd
AIFRONT_EVIDENCE=/absolute/evidence godot --path engines/godot --resolution 320x760 --script res://tests/visual_test.gd
```

The native contract journey exercises actual controls and presenter state. The process test uses an isolated executable fixture, not a provider. The windowed journey exercises Godot keyboard dispatch (Enter, Shift+Enter and Escape) and captures full screens. OS IME, screen-reader behavior, controller mapping and cross-platform provider execution require separate qualification.

## Export and qualification evidence

Install the official matching Godot 4.7.2 export templates, then:

```sh
godot --headless --path engines/godot --export-release macOS /absolute/output/AIFront.app
godot --headless --path engines/godot --export-debug "macOS QA" /absolute/output/AIFront-QA.app
```

The production preset excludes tests. The separate QA preset includes explicit offline/native-player qualification runners; neither preset bundles .NET or an AI-front runtime. The Windows wrapper resource is included in both.

On 2026-11-11, standard macOS Godot 4.7.2 editor import, three native headless journeys, desktop/320px keyboard and layout journeys, release application smoke and actual exported QA-player desktop/320px journeys passed. The official template archive's SHA-512 matched the published release manifest. The release `.app` passed strict/deep code-signature verification and was zipped locally.

Exactly one authorized Codex request from the actual exported native player succeeded using the existing official client's ChatGPT login. The host captured health 75 during setup, changed to 42 before Send, and the reply identified “Godot AI-front native example” and health 42. Two context captures and one Send were recorded; no retries, API-key fallback, other-provider inference or account changes occurred. Sanitized evidence is under `.local/test-results/godot-native/` in the repository workspace. Technical success does not resolve downstream provider distribution gates.

The plain fallback deliberately implements a conservative subset of Markdown rather than claiming full CommonMark rendering. Unsupported table/math source stays readable. Native OS IME, assistive technologies, controller input, Windows windowed/input flows, Linux and distribution signing/notarization remain separate qualification work.

The prepared local outputs are [the release app](../../.local/test-results/godot-native/export/AIFront.app), [its ZIP](../../.local/test-results/godot-native/export/AIFront-macOS.zip) and [the addon-only ZIP](../../.local/test-results/godot-native/export/AIFront-Godot-Addon.zip). The addon ZIP contains production GDScript, editor registration, UID files, the Windows PowerShell resource and an integration note; it excludes example/test scripts, credentials and all extra runtimes. [The artifact manifest](../../.local/test-results/godot-native/export/manifest.json) records SHA-256 values and the exact artifact source revision.

[The final Mac verification summary](../../.local/test-results/godot-native/summary.json) records thirteen successful editor/native/keyboard/export/package checks. Actual exported-player screenshots are under [desktop evidence](../../.local/test-results/godot-native/export-desktop/) and [320px evidence](../../.local/test-results/godot-native/export-narrow/); the single authorized Mac Codex observation is recorded separately in [the sanitized live result](../../.local/test-results/godot-native/live/result.json). [Windows qualification](../../docs/testing/native-windows-evidence.md) separately records one authorized native headless Codex request at `043d1c3`: two fresh captures, health 75→42, one Send and no retry/fallback. It does not establish Windows windowed/input behavior.

The native client setup screen prioritizes the detected/current Client file location and **Check and continue**. Its optional guide reuses the approved CLI catalog’s terminal-opening, installation, sign-in and location guidance. Copy buttons only copy text. Sign-in commands use the current executable field, with safe POSIX/PowerShell quoting and home-relative display; a missing location shows installation/location help instead of an unusable command. The guide regression and desktop/320px setup screens are recorded in `.local/test-results/godot-native/setup-{desktop,narrow}/`.

```sh
godot --headless --path engines/godot --script res://tests/setup_guide_test.gd
AIFRONT_EVIDENCE=/absolute/setup-evidence godot --path engines/godot --resolution 320x760 --script res://tests/setup_guide_test.gd
```
