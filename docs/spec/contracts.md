# Public integration contracts

These are semantic contracts, independent of language or rendering framework. The [C# contracts](../../src/AIFront.Core/Contracts.cs) are the first reference implementation, not a universal binary ABI.

## Provider metadata and setup

A provider descriptor has a stable ID, display name, icon identity, setup instructions, labeled setup links and capabilities. Icons need accessible names through the provider button; they must not be loaded from remote tracking URLs during normal rendering. Only implemented integrations appear as supported choices.

Configuration contains provider identity and provider-specific **nonsecret** setup values. The current CLI bridge uses an absolute executable path. No password or API-key field belongs in this setup flow.

The provider service exposes:

- **Check configuration:** return Ready, NeedsSetup, Unavailable or UnknownAuth without inference. UnknownAuth means the client can be tried but account status is not established. Checks must be cancellable and return safe diagnostic information.
- **Create session:** bind a session to that confirmed provider/configuration. Creating it must not send a prompt or silently select another account/provider.

Provider instructions may link to official installation, login and account facilities. Returning from an external link does not itself validate setup; confirmation checks it again.

## Chat session

Send accepts an attempt ID, user text, the captured context/guidance and bounded completed conversation history. The current text protocol emits delta, completed, error or cancelled events, carrying the same attempt ID. Completed text is only the remaining suffix after prior deltas, not a duplicate full response. Adapters using a full-response protocol normalize it to this contract.

Exactly one terminal event is accepted. Unknown, duplicate or stale events do not change current state. A session ending without a terminal response becomes an inline failure. Cancel targets one attempt; it must not cancel another conversation or all processes of that provider.

Adapters must bound output, normalize failures for user display and avoid raw stderr, credentials or stack traces in chat. Useful failure categories are setup/authentication, unavailable, quota, network, timeout, cancelled and unknown. A generic safe failure is preferable to guessing an authentication or billing cause. The initial bridge cannot classify every existing CLI failure yet.

Model IDs and tuning values are not bundled into the frontend. Use documented provider defaults or advertised capabilities. The attachment capability is false until the entire host-to-adapter path is implemented and tested; visible placeholder attachment controls are not support.

## Context and setup ports

The context source returns a read-only JSON object and optional developer guidance. It may capture asynchronously and must accept cancellation; hosts marshal to an engine thread where necessary. Context is supplied automatically, with no player-facing JSON review. The test app's JSON editor implements this port only for development.

The setup store loads and atomically saves provider configuration. Saves contain no conversation, context or credential material. It must respect cancellation before committing where possible; a save already committed cannot be assumed reversible merely because navigation changed afterward.

## ViewModel commands

Open, select provider, confirm setup, show settings, show providers, Back, edit draft, Send, Stop, Retry and Close are the required interactions. State supplies the current screen, catalog/candidate/active provider, readiness, messages, draft, waiting status, safe failure/retry state and attachment capability. A frontend must use this state rather than reimplement independent navigation or request logic.

Future host preferences, native authentication and richer content extend these contracts through capabilities. They must not make development controls or the sample HTTP server production dependencies.
