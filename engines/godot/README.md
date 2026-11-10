# Godot 4 source addon

> Legacy experiment. This is not the current [AI-front reference architecture](../../docs/spec/README.md).

Copy `addons/game_chat` into a Godot 4 project and enable **Game Chat** in Project Settings → Plugins. Add the `GameChat` custom Control to a scene, size it, and inject a `GameChatProviderSession`. Connect `context_requested` to a function that synchronously calls `set_context` with a minimal JSON object or array and optional developer guidance. It fires on open, on explicit review, and before each send while consent is active. Call `open_chat()` when showing it, `close_chat()` when hiding it, and `set_context` again after relevant state changes. The UI shows field types and guidance for review, and attaches them only after the player checks the sharing box. Turning sharing off discards the snapshot and stops automatic capture; use Review game state to preview and approve again. A failed or scope-changing refresh stops the send. Value-only updates keep that approval and do not interrupt an active reply; changed fields, types, array element structures, or guidance revoke it. Changing game or provider requires closing and reopening the chat and renewed approval. Closing stops capture. State and guidance together are limited to 16 KiB encoded; state is limited to eight nested levels. Rejected replacements clear the previous snapshot. No screenshots or save-file collection is provided.

Subclass `GameChatProviderSession` and implement availability, authentication status, send, cancellation, and events according to the [shared contract](../../docs/engines/contract.md). Connect a real provider only after its public-client flow, player entitlement, platform support, and distribution terms have been established. The base session is unavailable; it does not log in. Provider events must run on the Godot main thread; events emitted from worker threads are rejected. This UI is a starter: production work still needs accessible design, localization, input/controller and IME qualification, error handling, credential storage, and provider integration. Responses are limited to 64 KiB, displayed history to 256 KiB, and active requests to 120 seconds.

Open this folder as a project to run the offline demo. Its fixture echoes a message locally and is neither authentication nor an AI provider. The demo has no network access requirement.

To verify with a local Godot binary:

```sh
godot --headless --editor --path engines/godot --import --quit
godot --headless --path engines/godot --script res://tests/contract_test.gd
godot --headless --path engines/godot --quit-after 5
```
