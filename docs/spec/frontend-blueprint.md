# Building an AI-front frontend

This blueprint defines a reusable frontend for the user's own AI entitlement. The test app proves the contracts; .NET, a browser, a loopback server and desktop CLIs are reference choices, not requirements for every implementation.

## Integration recipe

1. **Define the execution target.** Identify the OS, architecture, shell and available provider route using the [platform contract](platforms.md). Resolve locally or accept an explicit host-supplied target. A renderer's browser or device may differ from the provider's execution environment.
2. **Connect the host ports.** Supply bounded read-only context, developer guidance, nonsecret setup storage and the host's open/close lifecycle. Implement the [public contracts](contracts.md); do not pass credentials through view state or context.
3. **Choose qualified adapters.** Each provider owns its setup metadata, approved account route, transport decoding and error mapping. Apply the [provider onboarding requirements](provider-onboarding.md). No shared billable key or automatic funded fallback is part of AI-front.
4. **Implement one interaction controller.** Use MVVM, MVP or an equivalent headless-testable state machine. Implement the [interaction contract](interaction.md) once; views forward commands and render immutable state. Provider changes, cancellation, retries and context capture must not be independently reimplemented in each screen.
5. **Consume normalized content.** Follow the [response contract](content.md). A basic frontend displays the required plain-text fallback. A capable renderer may safely render supported formatting. Provider JSON decoding never belongs in individual chat widgets.
6. **Provide native presentation.** One host action opens AI-front. Implement its provider/setup/chat/settings flow, focus, keyboard or touch handling, waiting state, inline recovery and close behavior. Optional controls appear only when the complete integration supports them.
7. **Qualify the actual target.** Use the acceptance cases below, then native installation/account checks. A browser fixture, successful build or another OS's result does not qualify this frontend.

## Responsibilities

| Component | Owns | Must not assume |
| --- | --- | --- |
| Host | Context selection, lifecycle, execution environment, persistence implementation | That a frontend can safely read arbitrary host files or secrets |
| Controller | Navigation, setup state, attempts, retries, history and content normalization | That every provider is a CLI or every renderer supports Markdown |
| Provider adapter | Account route, capabilities, wire decoding, safe errors, platform setup | That raw JSON/stdout is automatically user-facing assistant content |
| Renderer | Layout, accessible input, safe presentation, readable fallback | That model output is trusted HTML or executable markup |
| Test harness | Fixtures, context editor, fault injection, renderer simulation | That its controls or HTTP endpoints belong in the production frontend |

## Required acceptance evidence

- First open, valid saved setup, missing client, expired/invalid setup and an unavailable target all have a usable next action.
- Setup follows the adapter's declared method. Browser-account setup has no executable-path field; verify browser handoff, declined or missing inference permission, cancellation, reconnect and disconnect. A sign-in callback may activate only its current attempt. Account credentials stay in the adapter's protected runtime storage.
- Context is automatic and fresh per attempt. Failed capture never silently reuses old state. A JSON context editor or approval gate is not part of the user flow.
- A new or unfamiliar provider goes through the same content pipeline. Plain responses, Markdown, recognized response wrappers, intentional JSON, code and unsafe markup behave according to the content contract.
- The frontend works with a plain-text-only renderer. Formatting support cannot be required to understand an answer.
- Send/Stop, explicit Retry, late callbacks, cancelled setup, changing providers and closing do not duplicate usage, mix histories or lose unsent work.
- Selecting the active provider or continuing its unchanged connection resumes the same conversation without sign-in or another setup check. Explicit account/client management remains reachable; Back returns to its entry screen. Saved account actions and adding an account remain distinct and usable at narrow widths.
- Keyboard/touch input, composition, reading older messages, narrow layouts and accessibility are checked in the actual presentation environment.
- Credentials remain with the approved provider mechanism. No rendering failure, missing subscription or unsupported OS selects a billable alternative.

Record build, offline, native input, live-account and distribution evidence separately. Keep provider-specific findings in [individual guides](../providers/README.md), and use the [test app](../../apps/AIFront.TestApp/README.md) as a conformance reference rather than copying its development shell into a product.

## Development shell versus AI-front

The AI-front pane contains only the frontend. Mode selection, fixture scenarios, context editing and a text-only renderer switch belong in a separate developer pane. Closing that pane must leave a complete product interaction. An external fixture badge may explain that responses are simulated without becoming a required production feature.

Platform-specific additions such as game pause, a native overlay or a mobile sheet belong to the embedding host. They must preserve these contracts and must not redefine provider access or funding.

The [native Unity/Godot implementations](../../engines/README.md) demonstrate two execution choices: compatible shared managed libraries inside Unity, and GDScript ports in standard Godot. They share semantic contracts/conformance data, not a mandatory extra runtime. Their [end-to-end evidence](../testing/engine-e2e.md) separates native UI, provider processes, real account usage and release qualification.
