# Native Godot AI-front

Godot 4.7 standard builds run this native addon without .NET, an AI-front worker, a web server or a browser pane. The native view/presenter and injectable provider ports implement the [portable blueprint](../../docs/spec/frontend-blueprint.md). Existing installed official provider clients remain optional dependencies of their particular routes.

## Host integration

Copy `addons/game_chat` into your project and enable **AI-front** in Project Settings → Plugins. Add the `GameChat` custom Control to a scene. Set a writable nonsecret `settings_path`, a stable host identity for direct ChatGPT, and provide a synchronous main-thread `context_source` callable:

```gdscript
chat.application_id = "com.example.my-game"
chat.application_name = "My Game"
chat.context_source = func():
    return {
        "state": {"level": level, "health": player_health},
        "guidance": "Explain this game's read-only state."
    }
chat.open_chat()
```

`state` must be a JSON-compatible Dictionary; the root must be an object; state plus guidance is bounded to 16 KiB/eight levels. Native typed dictionaries cannot represent duplicate object keys; nested arrays are allowed. Capture occurs on initial setup, reopens and freshly before every explicit send/retry. Invalid capture blocks inference and preserves the question. There is no JSON review or sharing gate. `close_chat()` stops capture and active requests while preserving work for reopening. Freeing the view stops owned processes. The host chooses its own pause policy; the UI and deadline processing continue while the game is paused.

On macOS, a configured host with the native credential extension offers direct ChatGPT first and Codex second. Existing saved Codex configuration resumes unchanged. Hosts without a supported protected store or explicit application identity retain Codex. To add a separately qualified route, supply `provider_ports: Array[AIFrontProviderPort]` before opening. Ports own provider authentication, transport decoding and setup metadata; the presenter owns navigation, history, bounded context, cancellation and response normalization. Credentials must not enter descriptors, setup files, context or view state. Account ports must implement saved-account/sign-in actions using their approved native flow and protected credential storage; opening a provider website is not an implemented account adapter.

## Direct ChatGPT route

`AIFrontChatGptProvider` implements the documented OAuth/Responses protocol independently of DevKit, using standard Godot HTTPClient, Crypto, TCPServer and native controls. It requires the embedding host's truthful `application_id` and `application_name`; do not share the example identity between products. The in-process macOS GDExtension protects its host-namespaced vault in Keychain and serializes updates across app instances. It adds no separate executable or runtime. The shipped native library is macOS-only. Other protected-storage targets remain unqualified; omit `addons/game_chat/native` when using only Codex on another platform to avoid unsupported-library import errors.

**Continue with ChatGPT** opens the default browser for PKCE/state/nonce authorization with a dynamic loopback callback. Issued per-registration client IDs are saved before exchanging the code. RS256/JWKS identity, subject/client binding and the explicit plan-use scope are checked separately. Identity-only saved registrations request fresh plan consent on explicit Reconnect. Saved registrations resume without another browser sign-in; Ready Chat and Settings show the adapter-provided **Using ChatGPT plan** indicator beside account/model controls. Settings supports account switching, reconnect, usage and sign-out of only the selected registration. Sign-out keeps registration mappings and distinguishes unconfirmed remote revocation.

Models come from the account-authorized catalog and require an explicit selection; no model ID is bundled. Inference sends message-array input with `store: false`, streaming and no tools. Native incremental SSE decoding rejects malformed UTF-8, oversized output, failed/incomplete terminal events and missing completion. Stop closes only the active request, removes its partial output and preserves the question. Completed text uses the common normalization/plain-fallback boundary.

Rotating refreshes finish durable persistence even after Send cancellation. Replacement tokens are checkpointed before refreshed identity validation; transient JWKS failures resume validation without rotating again. Pending identity lifetime uses the locally recorded receive time, and expired successor access is refreshed before use. A failed vault write retains its exclusive lease and replacement in memory for retry. A retained in-process runtime completes rotation and retries pending persistence after host scene teardown; closing the process before a successful retry remains an unavoidable persistence limit. Terminal invalid refresh credentials are cleared while transient failures preserve them. Tokens never enter setup JSON, descriptors, view state or logs.

The [provider assessment](../../docs/providers/chatgpt-sign-in.md) separates technical behavior, account eligibility and each host's distribution permission. No live account access or direct inference is established by these offline checks, and there is no API-key or alternate-payer fallback.

## Codex route

The first real route is the installed official Codex CLI with a user ChatGPT login, exercised on macOS and Windows ARM64 within the limits below. Set `AIFRONT_CODEX_PATH` or select an absolute executable path. Discovery checks PATH, the standard macOS app bundle and the bounded official Codex plugin app-bundle location. Setup checks version, required isolation flags and exact ChatGPT login mode without inference. API-key/unknown login modes are rejected; model choice remains provider-managed.

Every request rechecks setup and uses the established read-only, ephemeral, ignored-user-config transport flags with shell/tools/hooks/plugins/apps/browser/computer/image execution disabled. Strict ordered event decoding rejects tool events. An allowlisted environment excludes API keys and endpoint overrides. POSIX launches use a fixed shell command with separately passed arguments, isolated 0700 workspace and 0600 UTF-8 prompt input; user messages never become shell code or command-line arguments. Nonblocking pipes prevent game-loop stalls. Completion, Stop, timeout and teardown remove prompt files and stop the owned process tree; startup removes stale owned workspace input. Responses are bounded to 64 KiB, history to 20 turns/64 KiB, displayed messages to 256 KiB and active turns to 120 seconds.

Linux is implemented but unqualified. Windows uses its built-in PowerShell 5 process wrapper with protected input, redirected stdin, allowlisted child environment and taskkill tree cancellation. Windows ARM64 standard Godot 4.7.2 editor import, native fixture journey, shared conformance and native process/environment/cancellation checks passed on 2026-11-11; the separate authorized native headless live result is recorded below; this does not establish windowed/input qualification. Include the addon’s `.ps1` resource in exports. Poe is not implemented here; there is no website placeholder or billable fallback. Provider-specific permission and downstream distribution gates still apply; see [Codex research](../../docs/providers/codex-cli.md).

The shared native normalizer produces canonical text, declared format and readable plain fallback for every provider. Conservative Markdown fallback handles headings, emphasis, lists, links and code; unsupported tables/math remain readable source. The view renders safe literal plain content. The shared recognized single `response` envelope is extracted for ordinary conversational output; explicit JSON/code requests and arbitrary JSON remain intact. HTML/BBCode are never executed and remote images are not loaded.

## Example and checks

Open this folder in standard Godot. The example provides a game launcher and bounded live game-state callback. `AIFRONT_FIXTURE=success|error|slow|invalidsetup` injects a development-only offline account with six models and realistic metadata; it never authenticates or contacts a provider. The addon itself has no fixture dependency.

```sh
godot --headless --editor --path engines/godot --import --quit
godot --headless --path engines/godot --script res://tests/contract_test.gd
godot --headless --path engines/godot --scene res://tests/chatgpt_test.tscn
godot --headless --path engines/godot --scene res://tests/chatgpt_transport_test.tscn
godot --headless --path engines/godot --scene res://tests/chatgpt_teardown_test.tscn
godot --headless --path engines/godot --scene res://tests/chatgpt_keychain_test.tscn
AIFRONT_EVIDENCE=/absolute/direct-evidence godot --path engines/godot --resolution 320x640 --scene res://tests/chatgpt_ui_test.tscn
godot --headless --path engines/godot --script res://tests/process_test.gd
godot --headless --path engines/godot --script res://tests/conformance_test.gd
AIFRONT_EVIDENCE=/absolute/evidence godot --path engines/godot --resolution 320x760 --script res://tests/visual_test.gd
```

The native contract journey exercises actual controls and presenter state. The process test uses an isolated executable fixture, not a provider. The windowed journey exercises Godot keyboard dispatch (Enter, Shift+Enter and Escape) and captures full screens. OS IME, screen-reader behavior, controller mapping and cross-platform provider execution require separate qualification.

## Export and qualification evidence

On 2026-11-22, standard Godot 4.7.2 macOS ARM64 native offline checks passed for RSA/JWKS identity, actual loopback OAuth callback, missing grant, account resume, refresh/cancel/rotation, failed-write recovery, delayed-refresh timing, pending-ID expiry and terminal invalid credentials. An actual HTTPClient loopback fixture passed incremental SSE with split UTF-8, a delta before connection completion, terminal completion without EOF, open-stream cancellation and structured failure (three synthetic inference requests). The native direct-account UI passed 900×720 and 320×640 keyboard/account/draft/quota/settings journeys (one synthetic inference request each). These are separately scoped from the historical Codex qualification below. Fresh addon ZIP import/runtime smoke and macOS release/QA exports passed. The actual QA player passed the same protocol, native HTTP stream, scene-teardown and desktop/narrow account journeys. A retained runtime persisted a delayed rotating token after its provider Node was freed, retried a failed protected write, resumed the newest checkpoint and released itself (zero inference requests). The actual exported player also passed isolated Keychain UTF-8 round-trip/replacement/deletion, instance/process lock exclusion and integrated provider refresh/verified save/revocation through Keychain (zero inference). Both current applications passed strict/deep code-signature verification. No direct live or distribution qualification is claimed.


Install the official matching Godot 4.7.2 export templates, then:

```sh
godot --headless --path engines/godot --export-release macOS /absolute/output/AIFront.app
godot --headless --path engines/godot --export-debug "macOS QA" /absolute/output/AIFront-QA.app
```

Exported QA uses `AIFRONT_CHATGPT_QA=protocol|transport|teardown|ui|store|keychain` before normal setup; exported templates do not honor the editor’s `--script` override. UI capture also sets `AIFRONT_EVIDENCE`; `AIFRONT_ISOLATED_QA=1` isolates normal example startup without enabling a journey.

The local addon ZIP is macOS-specific and includes the credential descriptor/library and native interface notice. Build the library from this repository with `./engines/godot/native/build.sh`; its compiler is a build dependency, not a player runtime. No archive is publication approval.

The production preset excludes tests and native build sources; it includes the addon credential GDExtension descriptor and library. The separate QA preset includes explicit offline/native-player qualification runners; neither preset bundles .NET or an AI-front runtime. The Windows wrapper resource is included in both.

On 2026-11-11, standard macOS Godot 4.7.2 editor import, three native headless journeys, desktop/320px keyboard and layout journeys, release application smoke and actual exported QA-player desktop/320px journeys passed. The official template archive's SHA-512 matched the published release manifest. The release `.app` passed strict/deep code-signature verification and was zipped locally.

Exactly one authorized Codex request from the actual exported native player succeeded using the existing official client's ChatGPT login. The host captured health 75 during setup, changed to 42 before Send, and the reply identified “Godot AI-front native example” and health 42. Two context captures and one Send were recorded; no retries, API-key fallback, other-provider inference or account changes occurred. Sanitized evidence is under `.local/test-results/godot-native/` in the repository workspace. Technical success does not resolve downstream provider distribution gates.

The plain fallback deliberately implements a conservative subset of Markdown rather than claiming full CommonMark rendering. Unsupported table/math source stays readable. Native OS IME, assistive technologies, controller input, Windows windowed/input flows, Linux and distribution signing/notarization remain separate qualification work.

The recorded local export produced a release app, an app ZIP and an addon-only ZIP. The addon ZIP contained production GDScript, editor registration, UID files, the Windows PowerShell resource and an integration note; it excluded example/test scripts, credentials and all extra runtimes. The private local artifact manifest recorded SHA-256 values and the exact artifact source revision. Generated outputs and raw evidence are not included in a fresh checkout; reproduce exports with the commands above.

The recorded Mac verification summary covered thirteen successful editor/native/keyboard/export/package checks, with exported-player desktop/320px screenshots and a separate sanitized live result. Those local evidence artifacts are not shipped in this repository. [Windows qualification](../../docs/testing/native-windows-evidence.md) separately records one authorized native headless Codex request at `043d1c3`: two fresh captures, health 75→42, one Send and no retry/fallback. It does not establish Windows windowed/input behavior.

The native client setup screen prioritizes the detected/current Client file location and **Check and continue**. Its optional guide reuses the approved CLI catalog’s terminal-opening, installation, sign-in and location guidance. Copy buttons only copy text. Sign-in commands use the current executable field, with safe POSIX/PowerShell quoting and home-relative display; a missing location shows installation/location help instead of an unusable command. The guide regression and desktop/320px setup screens are recorded in `.local/test-results/godot-native/setup-{desktop,narrow}/`.

```sh
godot --headless --path engines/godot --script res://tests/setup_guide_test.gd
AIFRONT_EVIDENCE=/absolute/setup-evidence godot --path engines/godot --resolution 320x760 --script res://tests/setup_guide_test.gd
```
