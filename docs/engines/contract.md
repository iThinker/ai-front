# Native engine integration contract

Unity and Godot implement the [portable AI-front contracts](../spec/contracts.md) with native engine UI. Unity uses compatible managed libraries in its existing runtime; standard Godot uses GDScript. Neither embeds the test app, its development controls or its HTTP endpoints. No additional AI-front runtime executable is required. An installed official CLI is a prerequisite only for a provider route that uses it.

## Host responsibilities

- Supply one Open action and a stable host/application identity for nonsecret setup storage. Keep development fixtures visibly separate from a real provider connection.
- Capture a fresh, minimal JSON **object** plus optional developer guidance on the engine main thread when opening and before each Send/Retry. Capture failure, ambiguous keys or exceeded bounds aborts the attempt; never reuse stale context. No user-facing JSON review or sharing gate is involved.
- Keep input focus inside visible chat. Enter sends, Shift+Enter inserts a newline, Stop cancels the active attempt and closing returns focus to the host. Pause behavior is an explicit host policy, not a provider feature.
- Marshal provider completions onto the engine main thread. Preserve attempt identity across asynchronous callbacks; ignore late events after cancellation, provider changes or teardown.
- Close stops capture and active work while retaining the in-memory draft/conversation for reopening. Destroying the host releases owned processes, listeners and subscriptions. Do not cancel unrelated provider clients.
- Open interactive HTTP(S) links in the user's external browser. Do not execute links, markup or suggested commands simply because a response contains them.

## Provider and presentation responsibilities

Providers own their route, approved authentication, setup guidance, errors and response extraction. Installed-client credentials stay with the official client. Direct account adapters need qualified native browser callbacks and protected storage; implementing the screen does not establish those capabilities on a new engine/OS. Only usable, qualified routes appear as real provider choices; an offline fixture must not masquerade as a signed-in account.

Views consume normalized text and its readable plain fallback. Provider JSON parsing belongs to the adapter/content boundary, not the chat widget. The provider/setup/chat/settings flow, screen-scoped recovery, saved-provider resume and model-search threshold follow the [interaction contract](../spec/interaction.md). Native renderers may start with safe plain text; rich rendering is optional.

Use the shared limits: message and context/guidance each 16 KiB UTF-8, context depth eight, reply 64 KiB, completed history at most 20 turns/64 KiB, displayed history 256 KiB and a 120-second request deadline. Failed/partial replies never enter completed model history. No automatic retry or billable provider/model fallback is allowed.

The old consent/schema-review engine API is superseded. Historical mods and the Unreal binding are not automatically migrated by this contract. See the [end-to-end plan](../testing/engine-e2e.md) for evidence required before calling an engine/provider/platform combination supported.
