# AI-front interaction contract

## Screens

| Screen | Required elements | Transitions |
| --- | --- | --- |
| Host launcher | One Open AI-front action | Validate saved setup; usable → Chat, absent/invalid → Providers |
| Providers | Supported provider buttons with name and icon | Choose → Setup; Back returns to Settings when connected, otherwise launcher |
| Setup | Provider name, clear instructions, relevant links, required nonsecret configuration, Back, confirm | Back → Providers; successful confirmation → Chat |
| Chat | Conversation, composer, Send/Stop, Settings, waiting feedback; optional attachments | Settings → Settings; dismiss → launcher |
| Settings | Change provider, Back | Change provider → Providers; Back → Chat |

```mermaid
stateDiagram-v2
    Launcher --> Providers: Open / missing or invalid setup
    Launcher --> Chat: Open / saved setup usable
    Providers --> Setup: Select provider
    Setup --> Providers: Back
    Setup --> Chat: Confirm usable setup
    Chat --> Settings: Settings
    Settings --> Providers: Change provider
    Settings --> Chat: Back
    Chat --> Launcher: Close
```

The same Providers screen handles both first use and invalid saved setup. Invalid setup must not silently select another provider. A setup check must not perform inference. Providers that cannot verify account status must say so; an explicit confirmation can accept a usable experimental client with unknown authentication, but must not label its login verified.

Back cancels pending setup navigation. Choosing a candidate is not a provider switch. Only confirmation commits a new setup; a changed provider/configuration cancels the previous request and starts a new conversation. The reference app saves only provider identity and executable path.

## Chat behavior

- Focus the composer when chat opens. Enter sends; Shift+Enter inserts a newline where supported. Preserve drafts during navigation.
- Accept one active turn per conversation. Show waiting or streaming feedback and offer Stop while active. Send may become Stop, or be disabled while a separate Stop action is shown. Do not invent percentages or an ETA.
- Keep user and assistant messages distinguishable and scrollable. Appending output should not pull a reader away from older messages. Return focus without interrupting typing.
- Render provider content as text or safely rendered formatting, never executable markup.
- Show failures inline with the associated latest turn and an explicit Retry action when retry is possible. Navigating to Settings and back must not erase the failure or draft.
- Retry creates a new attempt for the same visible user turn, captures fresh context and does not duplicate that user's message. Never retry automatically: the provider may already have processed a failed request.
- Stop cancels the active attempt and suppresses late output. A local cancellation is not proof that the provider stopped processing or charging.
- Attachments are hidden unless both the frontend host and provider adapter support them. The first reference implementation is text-only.

Opening, checking setup and editing context must not generate a reply. Reopening can retain the in-memory conversation; persistent history is outside version 0.1. Host-specific behavior such as game pause belongs to an embedding integration, not AI-front's core screen logic.

## Test app only

Development controls sit outside the AI-front surface and are visibly labeled. They may edit sample context, switch between fixtures and installed clients, simulate errors/delays/setup invalidation, inspect the last synthetic request and reset test state. Fixture mode must remain visibly identified on every screen; it must never imply a real account or provider response.
