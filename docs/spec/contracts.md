# Public integration contracts

These are semantic contracts, independent of language or rendering framework. The [C# contracts](../../src/AIFront.Core/Contracts.cs) are the first reference implementation, not a universal binary ABI.

## Provider metadata and setup

A provider descriptor has a stable ID, display name, icon identity, setup instructions, labeled setup links and capabilities. Icons need accessible names through the provider button; they must not be loaded from remote tracking URLs during normal rendering. Only implemented integrations appear as supported choices.

An optional structured setup guide supplies the host platform, instructions for opening its terminal, ordered steps with titles/text and optional copyable commands, expected results after commands, and guidance for locating an existing client. A step may supply executable arguments so the view can compose a correctly shell-quoted command using the selected path, including installations outside PATH. Provider-specific facts belong to the adapter's metadata; views render them consistently. Installation commands must be grounded in official instructions and are never executed by rendering or copying them.

Configuration contains provider identity and provider-specific **nonsecret** setup values. The current CLI bridge uses an absolute executable path. No password or API-key field belongs in this setup flow.

Setup method is a provider capability. Installed-client setup uses discovery and executable paths; browser-account setup uses an opaque connection reference and a provider-approved sign-in action. A frontend must not require a file path or terminal instructions for an account-based adapter. Account status may expose safe connection and entitlement information, never credentials or raw authentication responses.

When the provider supports saved registrations, identify them with stable opaque connection references and distinct readable labels. Allow choosing an existing registration or adding another. Email alone cannot identify a workspace or registration. Bind a chat session to its confirmed connection; a later login must not silently redirect that session to another account. Retain nonsecret registration mappings after sign-out when the provider requires reuse, while clearing credential material. Changing the confirmed account clears account-bound conversation history.

The provider service exposes:

- **Check configuration:** return Ready, NeedsSetup, Unavailable or UnknownAuth without inference. UnknownAuth means the client can be tried but account status is not established. Checks must be cancellable and return safe diagnostic information.
- **Resolve a local client, when applicable:** return a path with its source and status: Unavailable, Expected, Found, Saved or Explicit. Discovery checks bounded known locations without executing candidates or scanning unrelated files. Normal resolution preserves saved/explicit choices; an explicit rediscovery action can request a fresh suggestion.
- **Create session:** bind a session to that confirmed provider/configuration. Creating it must not send a prompt or silently select another account/provider.
- **Resume the active connection:** return to its existing session without revalidation, registration, settings writes or session creation. Keep explicit configuration/reconnect separate from ordinary provider selection. A different saved account still requires a readiness check before activation.
- **Connect account, when applicable:** begin a cancellable browser authorization attempt, provide progress/recovery, and activate only its validated connection after explicit confirmation. Identity and inference permission are separate results. Preserve the previous connection and draft while a replacement is pending.
- **Disconnect account, when applicable:** cancel owned work, clear local credentials and account-bound history, and return a safe result that distinguishes local disconnection from confirmed remote revocation. Supply the provider's account/usage management link when available.

Provider instructions may link to official installation, login and account facilities. Returning from an external link does not itself validate setup; confirmation checks it again.

Local-client path metadata may include a home-relative display form. The canonical path still identifies the executable; changing between equivalent `~/…` and absolute spellings must not change the conversation. Only the current user's actual home path, at a complete directory boundary, is abbreviated. Host paths and usernames must not be baked into provider defaults.

## Chat session

Send accepts an attempt ID, user text, captured context/guidance, bounded completed conversation history and an optional response preference (`markdown` by default, `plain_text` or `json` for explicit preservation). The event protocol emits delta, completed, error or cancelled events with the same attempt ID. Text events declare their format consistently within one attempt. Completed text is only the remaining suffix after prior deltas, not a duplicate full response. Adapters using a full-response protocol normalize it to this contract.

Errors may supply a typed `ChatErrorCode`: authentication, model access/availability, credits, rate limits, invalid/oversized requests, provider/network failures or interrupted/oversized responses. The frontend maps these to safe, actionable wording. Adapters classify documented status/codes; they must not forward arbitrary response bodies, exception messages or credentials. Unknown errors use the generic fallback. Verify the category through the complete adapter-to-view path so useful recovery information is not discarded.

View state exposes errors relevant to its current screen. `CanRetry` is true only in Chat for a retained failed turn; invoking retry outside Chat does nothing. Navigating away does not erase the stored chat failure, draft or transcript. Setup, provider-selection and Settings-operation errors remain independent and clear when their cause is resolved.

Exactly one terminal event is accepted. Unknown, duplicate or stale events do not change current state. A session ending without a terminal response becomes an inline failure. Cancel targets one attempt; it must not cancel another conversation or all processes of that provider.

Adapters must bound output, normalize failures for user display and avoid raw stderr, credentials or stack traces in chat. Useful failure categories are setup/authentication, unavailable, quota, network, timeout, cancelled and unknown. A generic safe failure is preferable to guessing an authentication or billing cause. The initial bridge cannot classify every existing CLI failure yet.

Model IDs and tuning values are not bundled into the frontend. Use documented provider defaults or advertised capabilities. The attachment capability is false until the entire host-to-adapter path is implemented and tested; visible placeholder attachment controls are not support.

An optional model-catalog port declares whether explicit selection is required and returns provider-supplied IDs, display names and optional readable cost information, description and publisher. `ProviderModel.Description` and `ProviderModel.Publisher` are optional plain-text metadata; absent or malformed optional values must not prevent selecting an otherwise valid model. Adapters bound metadata and map only supported fields. The frontend escapes it, keeps long descriptions expandable, and shows the exact ID when it differs from the display name. Do not infer pricing units, account access, context limits or attachment support from unrelated fields.

A required selection gates Send; empty/unavailable catalogs offer recovery without inventing a model. Store the selected ID as nonsecret configuration. Reusing the same model preserves the session; changing it follows the documented conversation-reset behavior. A public catalog is not account-entitlement evidence, and missing pricing is not a free-use guarantee.

### Who manages model choice

Prefer provider-managed configuration where the **inference route** supports it. An account's website default, an automatic router and an API model default are different capabilities; never infer one from another.

| Supported route | Frontend behavior |
| --- | --- |
| Documented provider/account default | Omit model selection or use the documented selection mechanism. Offer an external management link if available. Do not invent a default alias. |
| Provider-managed bot/agent | Connect its nonsecret identifier once; let the owner configure the underlying model on the provider's site. Offer **Manage bot/agent** externally instead of a local model catalog. Qualify visibility, access, mutable behavior, tool permissions and funding first. |
| Explicit model required | Retain a user-confirmed identifier from supported metadata. Provide typing search when more than five selectable models are available; five or fewer can use a simple picker. |

This is selection guidance, not a new implemented C# capability. The current Poe adapter implements explicit catalog selection; its [public prompt-bot alternative](../providers/poe.md) is documented but not implemented. A bot name is a user-selected routing target, not a bundled model constant. A pasted bot URL must be validated and converted to that target by its adapter; it must never become an arbitrary inference endpoint. Do not publish a bot or change its visibility automatically. Reopening provider settings does not establish that edits reached API requests, that account defaults synchronize, or that tools/context behavior stayed unchanged. Record how changes are detected and when a fresh conversation is needed.

For catalogs above five selectable models, search filters the loaded catalog case-insensitively by display name, ID and publisher where supplied. The threshold uses the full catalog, so filtering down to five or fewer does not remove the search control. Show the result count, one Clear search action and an honest no-results state. Preserve query, input composition/focus and a pending selection across ordinary state updates; make a selection outside the filtered results explicit rather than silently replacing it. Provider changes reset the query. Reload may refresh metadata, but a removed selection cannot be confirmed.

Search, inspection and highlighting never send inference or automatically select the first result. Use explicit confirmation, preserve the draft and support keyboard operation. Local filtering does not re-fetch the catalog per keystroke. Keep pricing/details out of long option labels; show optional API metadata for the selected model in a readable details area. Missing prices remain unknown. These behaviors are implemented in the reference app; provider-managed defaults/bots still avoid a catalog when the route supports them.

## External browser host

Browser authorization is a user-initiated host action. A desktop host opens the provider-built authorization URI through the **user device's default browser handler**, independently of the embedded view. The view requests connection by provider/account; it must not supply an arbitrary URL or receive credentials/identity hints. Successful launch means the OS accepted the request, not that authorization succeeded.

The same host port handles **all user-activated external links**, including usage, setup/help and assistant links. General navigation accepts HTTP(S) addresses without embedded credentials; authentication still uses provider-built trusted URLs. Native hosts must reject file/custom/executable schemes, require a user action, bound launch time and surface safe failure/cancellation. Browser hosts protect the local launch endpoint against foreign requests. Rendering a model-supplied link must never launch it automatically. Normal, keyboard and modified/middle-click activation leave the frontend and its draft in place.

Native hosts may implement the port through their OS or extension API. Pure browser pages cannot guarantee escape from an embedded browser; a remote server must not open its own browser as a substitute for the user's. Without a suitable local bridge, expose an explicit manual action and an honest limitation. The reference app's auth failure recovery uses a short-lived opaque local link rather than returning a sensitive provider URL. Never silently fall back to embedded navigation or an OAuth popup.

## Assistant content

The controller normalizes all adapter output using the [response contract](content.md). Assistant messages expose `Text`, `Format` and a required `PlainText` fallback. Known response wrappers are extracted under the readable policy; explicit structured output, arbitrary JSON and code are preserved. History uses normalized content, not renderer-generated HTML. New providers receive this behavior through the common boundary; they still need correct assistant-channel extraction in their transport.

The reference .NET library exposes a shared Markdown parser configuration so its plain fallback and capable renderer agree. Other languages implement the same semantic and safety requirements rather than depending on that library. Safe HTML, when used, is renderer-local and is not the portable content format.

## Context and setup ports

The context source returns a read-only JSON object and optional developer guidance. It may capture asynchronously and must accept cancellation; hosts marshal to an engine thread where necessary. Context is supplied automatically, with no player-facing JSON review. The test app's JSON editor implements this port only for development.

The setup store loads and atomically saves provider configuration. Saves contain no conversation, context or credential material. It must respect cancellation before committing where possible; a save already committed cannot be assumed reversible merely because navigation changed afterward.

## ViewModel commands

Open, select provider, explicitly configure the active provider, confirm setup, continue a saved account, show settings, show providers, Back, edit draft, Send, Stop, Retry and Close are the required interactions. Selecting the active provider and confirming unchanged configuration resume the same chat. State supplies the current screen, catalog/candidate/active provider, readiness, messages, draft, waiting status, safe failure/retry state and attachment capability. A frontend must use this state rather than reimplement independent navigation or request logic.

Setup state also exposes whether a check is running and, for local clients, the candidate path's source/status. This supports progress, explicit rediscovery and corrective feedback without guessing readiness in the view.

Host preferences, additional authentication methods and richer content extend these contracts through capabilities. They must not make development controls or the sample HTTP server production dependencies.
