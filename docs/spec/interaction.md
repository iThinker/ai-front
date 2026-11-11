# AI-front interaction contract

## Screens

| Screen | Required elements | Transitions |
| --- | --- | --- |
| Host launcher | One Open AI-front action | Validate saved setup; usable → Chat, absent/invalid → Providers |
| Providers | Supported provider buttons with name and icon | Current provider → existing Chat; another provider → Setup; Back returns to Settings when connected, otherwise launcher |
| Setup | Provider name, method-appropriate inline instructions, supplemental official links, required nonsecret configuration, Back, confirm/connect | Back → Providers; successful confirmation → Chat |
| Chat | Conversation, composer, Send/Stop, Settings, waiting feedback; optional attachments | Settings → Settings; dismiss → launcher |
| Settings | Change provider, explicit account/client setup management, Back; disconnect and usage link when supported | Change provider → Providers; manage → Setup; Back → Chat; disconnect → Providers |

```mermaid
stateDiagram-v2
    Launcher --> Providers: Open / missing or invalid setup
    Launcher --> Chat: Open / saved setup usable
    Providers --> Setup: Select provider
    Providers --> Chat: Select active provider
    Setup --> Providers: Back
    Setup --> Settings: Back from explicit management
    Setup --> Chat: Confirm usable setup
    Chat --> Settings: Settings
    Settings --> Providers: Change provider
    Settings --> Setup: Manage account or client setup
    Settings --> Chat: Back
    Chat --> Launcher: Close
```

The same Providers screen handles both first use and invalid saved setup. Invalid setup must not silently select another provider. A setup check must not perform inference. Providers that cannot verify account status must say so; an explicit confirmation can accept a usable experimental client with unknown authentication, but must not label its login verified.

Back cancels pending setup navigation. Choosing a candidate is not a provider switch. Only confirmation commits a new setup; a changed provider/configuration cancels the previous request and starts a new conversation. The setup store saves only provider identity and nonsecret configuration; account credentials are stored separately by the adapter.

Selecting the active provider resumes the existing chat without a readiness check, browser authorization, settings write or session replacement. Preserve its transcript, draft, retry state, readiness and any active turn. Explicit management stays reachable from Settings so this shortcut cannot hide setup repair or account changes. Back from management returns to Settings; Back from a provider-selection setup returns to Providers.

## Complete setup

- Explain account eligibility and give concise numbered steps for the host platform: open the terminal app, install, sign in, optionally locate the installed client, then connect. Explain how to paste and run each command and what to expect afterward. Show commands in separate copyable code blocks, including path lookup; error messages refer to the relevant step instead of burying executable commands in prose. Official links supplement the instructions. Copying a command must not execute it.
- For a local-client adapter, prefill a discovered installation or a clearly labeled expected location. Preserve saved and manually entered paths. A suggested path is not a detected installation, and finding a file is not proof of login or compatibility.
- Explain how to find a custom installation. Offer explicit rediscovery after installation without restarting AI-front; only that action may replace a stale saved path with a newly discovered location.
- Path-lookup instructions explain which output to copy, where to paste it and what to do if no path is returned. Display paths within the current user's home folder with `~`; obtain that folder from the operating system. Keep canonical absolute paths for checks, execution and identity comparison. Copied shell commands must expand the home-folder prefix correctly rather than quote `~/…` as a literal filename.
- Show progress while checking setup, prevent duplicate checks and keep Back usable. Explain failures with a next action: correct the path, install a compatible client or sign in. Preserve entered configuration so it can be corrected.
- Missing or invalid saved setup returns to provider selection with an explanation. A changed or invalidated saved provider must not carry the previous provider's conversation into a new session.

For a browser-account adapter, replace installation/path controls with concise account eligibility and sign-in steps. A user-initiated action opens the provider's trusted browser flow; show waiting feedback with Cancel and keep Back/Close usable. Validate the returned account and inference permission before entering chat. A cancelled, denied or expired attempt has an inline explanation and explicit retry; it never consumes a test prompt. Offer account usage management and disconnect in Settings. Local disconnection must remain effective even when remote revocation cannot be confirmed; explain that distinction with the provider's account-management link.

The host opens authorization in the system's default browser so it can reuse that browser's existing session, even when the frontend is embedded in VS Code or another app. Keep the frontend waiting in place. Provider consent or reauthentication may still be required. Explain native-launch failures and offer an explicit manual recovery action; no invisible switch to an embedded browser. Successful saved setup must provide a clear path into chat rather than leave users stranded on a connection-status page.

Usage, installation/help and assistant links use the same external-browser handoff. Link activation must not replace the AI-front pane or open another embedded page. Preserve the current screen, draft and conversation; announce launch failures with retry/copy guidance. Offline fixtures label simulated launches clearly.

Show saved accounts in distinct rows or cards. **Open chat** reuses a connected account locally; reusing the active configuration preserves its session without another setup check. A different saved connection is checked before activation. **Reconnect** explicitly starts browser authorization, and **Use another account** is a separate secondary action below the saved list. Disconnected accounts require sign-in. Guidance and progress labels must distinguish a local connection check from browser sign-in; never open OAuth merely because the user wants to continue an existing chat.

Executable paths and terminal commands are requirements of CLI adapters. Frontends render the adapter's declared setup method rather than embed provider-specific instructions or require every provider to install a client.

## Chat behavior

- Focus the composer when chat opens. Enter sends; Shift+Enter inserts a newline where supported. Preserve drafts during navigation.
- Do not send blank messages, double-submit an active send or interpret an input-method composition key as Send. Rejected input stays editable; a failed local submission must not discard the draft.
- Accept one active turn per conversation. Show waiting or streaming feedback and offer Stop while active. Send may become Stop, or be disabled while a separate Stop action is shown. Do not invent percentages or an ETA.
- Keep user and assistant messages distinguishable and scrollable. Appending output should not pull a reader away from older messages. Return focus without interrupting typing.
- Render the normalized content contract, using safe supported formatting or its plain-text fallback. Extracted response wrappers must not appear as JSON chat bubbles; intentional JSON/code stays intact. Never execute provider markup or load model-supplied remote images.
- Show failures inline with the associated latest turn and a secondary Retry action when retry is possible. Keep the message and recovery control together, with space before the composer. Hide chat failures and Retry while visiting Settings, provider selection or setup; returning to Chat restores the failure and draft. Genuine setup, catalog or Settings-operation failures appear only on their own screen. Clear stale operation errors when that operation succeeds or its connection is replaced.
- Retry creates a new attempt for the same visible user turn, captures fresh context and does not duplicate that user's message. Never retry automatically: the provider may already have processed a failed request.
- Stop cancels the active attempt and suppresses late output. A local cancellation is not proof that the provider stopped processing or charging.
- Attachments are hidden unless both the frontend host and provider adapter support them. The first reference implementation is text-only.

Opening, checking setup and editing context must not generate a reply. Reopening can retain the in-memory conversation; persistent history is outside version 0.1. Host-specific behavior such as game pause belongs to an embedding integration, not AI-front's core screen logic.

If the provider requires a model, show its dynamic choices before chat can send. Explain that account access and usage costs still apply; do not imply that a catalog entry or null price authorizes free use. Chat has **one** compact Change model control beside the current model, plus one Settings action. Do not repeat these under an error. Settings groups Model, Account/client setup and Provider controls, with one Back to chat action and a visually separate Disconnect action. Long labels wrap without squeezing controls together.

With **more than five** selectable models, include a labeled typing search by name, ID or publisher. Smaller catalogs can use a simple picker. Keep search visible as results narrow; show counts, a single Clear search action and empty-result recovery. Selection remains explicit. Searching must preserve the composer draft, keyboard focus and IME composition without sending messages or repeatedly fetching metadata. Present available description, publisher and pricing information below the chosen model, with long descriptions expandable; keep option labels concise and missing fields unobtrusive. Filtering must not silently replace a pending choice, and reloading must reject a choice that is no longer available.

Browsing or cancelling the picker and same-model selection preserve work. Back returns to the originating screen. A different model starts a new conversation with that change explained; preserve the unsent draft or last failed question for explicit Send, never automatically resend it. Failed or unfinished turns retain their recovery affordance across Close/Open; if a retryable turn lacks an error description, show an honest generic incomplete-request message and Retry. Typed provider failures distinguish sign-in, model access, quota and transient problems instead of directing every failure to setup.

## Test app only

Development controls sit in their own pane outside the AI-front surface and are visibly labeled. Mode selection must not sit above the chat inside the product pane. The developer pane may edit sample context, switch between fixtures and installed clients, simulate errors/delays/setup invalidation, disable rich rendering to exercise fallback, inspect the last synthetic request and reset test state. A fixture badge outside the product pane remains visible; it must never imply a real account or provider response.

Fixture setup requires no installation or login. Changing test mode takes effect immediately and explains the session reset. Applying edited context is a separate action; changing mode must not silently apply unfinished context edits. Keep development controls secondary to the frontend being tested.
