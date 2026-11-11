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

`state` must be a JSON-compatible Dictionary; the root must be an object; state plus guidance is bounded to 16 KiB/eight levels. Native typed dictionaries cannot represent duplicate object keys. Capture occurs on initial setup, reopens and freshly before every explicit send/retry. Invalid capture blocks inference and preserves the question. There is no JSON review or sharing gate. `close_chat()` stops capture and active requests while preserving work for reopening. Freeing the view stops owned processes. The host chooses its own pause policy; the UI and deadline processing continue while the game is paused.

The default provider port is `AIFrontCodexProvider`. To add a separately qualified route, supply `provider_ports: Array[AIFrontProviderPort]` before opening. Ports own provider authentication, transport decoding and setup metadata; the presenter owns navigation, history, bounded context, cancellation and response normalization. Credentials must not enter descriptors, setup files, context or view state. Account ports must implement saved-account/sign-in actions using their approved native flow and protected credential storage; opening a provider website is not an implemented account adapter.

## Codex route

The first real route is the installed official Codex CLI with its existing ChatGPT login, currently exercised on macOS. Set `AIFRONT_CODEX_PATH` or select an absolute executable path. Discovery checks PATH and the standard macOS app bundle. Setup checks version, required isolation flags and exact ChatGPT login mode without inference. API-key/unknown login modes are rejected; model choice remains provider-managed.

Every request rechecks setup and uses the established read-only, ephemeral, ignored-user-config transport flags with shell/tools/hooks/plugins/apps/browser/computer/image execution disabled. Strict ordered event decoding rejects tool events. An allowlisted environment excludes API keys and endpoint overrides. POSIX launches use a fixed shell command with separately passed arguments, isolated 0700 workspace and 0600 UTF-8 prompt input; user messages never become shell code or command-line arguments. Nonblocking pipes prevent game-loop stalls. Completion, Stop, timeout and teardown remove prompt files and stop the owned process tree; startup removes stale owned workspace input. Responses are bounded to 64 KiB, history to 20 turns/64 KiB, displayed messages to 256 KiB and active turns to 120 seconds.

Linux is implemented but unqualified. Windows uses a built-in PowerShell 5 process wrapper with protected input, redirected stdin, allowlisted child environment and taskkill tree cancellation; it is implemented but not yet qualified. Include the addon’s `.ps1` resource in exports. Direct ChatGPT and Poe account routes are not implemented here; there is no website placeholder or billable fallback. Provider-specific permission and downstream distribution gates still apply; see [Codex research](../../docs/providers/codex-cli.md).

The shared native normalizer produces canonical text, declared format and readable plain fallback for every provider. Conservative Markdown fallback handles headings, emphasis, lists, links and code; unsupported tables/math remain readable source. The view renders safe literal plain content. The shared recognized single `response` envelope is extracted for ordinary conversational output; explicit JSON/code requests and arbitrary JSON remain intact. HTML/BBCode are never executed and remote images are not loaded.

## Example and checks

Open this folder in standard Godot. The example provides a game launcher and bounded live game-state callback. `AIFRONT_FIXTURE=success|error|slow|invalidsetup` injects a development-only offline account with six models and realistic metadata; it never authenticates or contacts a provider. The addon itself has no fixture dependency.

```sh
godot --headless --editor --path engines/godot --import --quit
godot --headless --path engines/godot --script res://tests/contract_test.gd
godot --headless --path engines/godot --script res://tests/process_test.gd
AIFRONT_EVIDENCE=/absolute/evidence godot --path engines/godot --resolution 320x760 --script res://tests/visual_test.gd
```

The native contract journey exercises actual controls and presenter state. The process test uses an isolated executable fixture, not a provider. The windowed journey exercises Godot keyboard dispatch (Enter, Shift+Enter and Escape) and captures full screens. OS IME, screen-reader behavior, controller mapping and cross-platform provider execution require separate qualification.
