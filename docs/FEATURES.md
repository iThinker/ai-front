# AI-front features

AI-front is a reusable frontend for users' own eligible AI subscriptions.

- One-button launch; saved setup is checked before entering chat.
- Provider selection with a name and icon for each supported integration.
- Selecting the active provider returns directly to its existing chat, preserving messages and drafts.
- Provider-appropriate setup: direct browser sign-in or an installed official client.
- Saved connected accounts open chat without signing in again; explicit reconnect, account switching, usage management and disconnect remain available where supported.
- Native default-browser handoff for authentication, help, usage and assistant links, with explicit failure recovery.
- Provider-supplied model choices where selection is required; no bundled model identifiers or claims that catalog availability means account entitlement.
- Typing search for catalogs over five models, with provider-supplied descriptions, publishers and pricing notes when available.
- Model switching directly from chat, with preserved drafts and failed questions; actionable sign-in, model-access, quota and connection errors.
- Inline platform-specific installation/sign-in steps, copyable commands, supplemental official links, Back and confirmation.
- Automatic client discovery, clearly labeled path suggestions, manual correction and explicit rediscovery after installation.
- A focused chat composer, conversation view, waiting/streaming feedback, Send/Stop and Settings.
- Readable formatted answers, recognized response-wrapper extraction and a plain-text fallback; intentional JSON/code is preserved.
- Inline failures with explicit Retry; no silent provider fallback or automatic resend.
- Automatic bounded host context, refreshed for each attempt without JSON reviews.
- Remembered nonsecret provider setup; credentials stay in the approved client or protected account adapter. Conversation and drafts stay in memory and survive navigation and rejected input; confirming another account starts a new conversation.
- Attachments only when both host and provider support them; hidden in the initial text-only app.

The [test app](../apps/AIFront.TestApp/README.md) adds mode selection, context editing, renderer simulation and simulated errors/delays in a separate developer pane. Those controls and its local web host are not production features.

See [the specification](spec/README.md) for required behavior and [progress](PROGRESS.md) for actual evidence. Existing game integrations are legacy experiments.
