# Engine integration contract

This source-level contract is shared semantically across engines; it is not a binary ABI or provider implementation. The game provides a session and a minimal JSON object or array snapshot with optional guidance. No companion or game-developer inference key is required by this interface. Provider adapters independently qualify player entitlement and client behavior.

## Current player flow

Context is automatic by default: capture locally on open and refresh before every send. A failed or invalid capture blocks that request; no stale snapshot or automatic retry is allowed. Opening does not initiate inference, and closing stops capture. Players do not review JSON or approve field schemas. Terraria uses the shared controller's automatic-context mode. Other source engine examples still implement the earlier explicit-sharing flow below and require UX alignment; this compatibility description is not the desired default experience.

## Legacy explicit-sharing API

- `is_available() -> bool`: whether the injected session can send now. The base session is unavailable.
- `auth_state() -> string`: provider-defined status such as `unavailable`, `signed_out`, or `ready`; availability is separate. This boundary does not implement sign-in.
- `send(request_id, request)`: start a request. IDs are unique within the UI instance. `request` contains `message` (string), `context_revision` (integer), and optionally `context` (JSON object or array) and `guidance` (developer-provided string). Both are attached only with consent.
- `event(request_id, kind, text)`: emit `delta`, `completed`, `error`, or `cancelled` on the engine main thread. Delta text is incremental; completed text is an optional final increment; error text is a user-facing failure. A session may emit synchronously. Sessions emit at most one terminal event and must eventually emit `completed`, `error`, or `cancelled` for an uncancelled request; the UI accepts only the active ID.
- `cancel(request_id)`: ask the session to stop. The UI invalidates the ID before calling cancel and ignores late results.

Opening chat or an explicit review-preview action may capture a local snapshot before consent so the player can inspect scope and guidance. Consent defaults off. Revoking it discards snapshot and guidance and stops automatic capture. A send with consent off must not invoke the snapshot supplier. Explicit review-preview requests a new snapshot and permits the player to approve again. Close or provider/game change clears state and cancels the active request. A closed chat must not capture state.

When consent is on, refresh synchronously before send. If the supplier fails, provides invalid data, or changes scope or guidance, cancel any active request, revoke consent, report the problem visibly, and abort the send. Never silently strip state or send a stale snapshot. No background inference is initiated by refresh. Every valid replacement increments the revision. Value-only updates preserve an active request with its captured context revision; the updated snapshot applies to the next send. Scope or guidance changes and invalid replacements cancel active requests. Never automatically resend.

Consent covers the current chat and provider, JSON structural scope (object field names and types and the set of array element structures), and exact developer guidance. Show scope and guidance before approval. JSON integer and floating-point values share the number type; an empty array becoming populated changes its scope. Implementations must copy state and reject context plus guidance over 16 KiB UTF-8 or nesting deeper than eight levels. Limit an individual response to 64 KiB and displayed history to 256 KiB; cancel an active request after a 120-second local deadline. Reject or visibly truncate overflow and invalidate late events. The game chooses a minimal state subset; screenshots and entire save files are out of scope. Provider credentials and transcripts are not part of the context API. A demo fixture is not authentication or a real provider.
