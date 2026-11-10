# AI-front execution plan

The [product brief](PRODUCT.md) and [specification](spec/README.md) supersede the earlier game-plugin plan. Preserve user-owned entitlement and zero AI-front/host-developer inference liability.

## Current phase: validate the portable implementation blueprint

| Work | Result | Next acceptance |
| --- | --- | --- |
| Scope and specification | Frontend recipe, interaction, architecture, response/platform contracts and onboarding gate written | Another frontend/agent can implement the contracts without adopting test-app-only choices |
| UI-independent application logic | MVVM core and injected provider/context/settings ports implemented | Exercise lifecycle and concurrency edge cases without rendering |
| Reference UI | Single-button launch, provider grid/setup, chat and Settings implemented | Owner walkthrough plus desktop/narrow/accessibility checks |
| Development facilities | Editable synthetic context, fixtures and fault scenarios outside AI-front | Reproducible tests without provider calls or credentials |
| Assistant output | Shared normalization, recognized JSON extraction, safe rich output and mandatory plain fallback | Apply the onboarding content fixtures to every new adapter/renderer |
| Existing-client integration | CLI bridge reuses current adapters; scoped Windows context checks passed for three owner accounts | Wider account/tool/distribution qualification; observe each provider's current release status |
| Direct account integration | ChatGPT browser authorization, saved accounts, protected storage and streamed responses implemented; offline protocol/UI/native-storage evidence | Owner consent and live inference; native platform and downstream deployment qualification |
| Windows qualification | Core/account lifecycle, native process cancellation, 24 direct-account protocol cases, DPAPI storage and 14 browser journeys pass; earlier native Edge smoke and three CLI live replies retained | Direct ChatGPT consent/inference, real IME/accessibility, native Windows x64 and wider provider qualification remain separate |
| Access research | OpenClaw routes and newly examined host APIs/CLIs documented | Prioritize supported app-specific ChatGPT authorization and official Copilot SDK qualification; treat Antigravity as release-blocked |
| Evidence | Core and headless browser checks pass; screenshots reviewed | Turn real findings into focused regressions and spec decisions |

## Iteration order

1. Define a concrete screen transition or public contract and its effect on another frontend/provider/platform.
2. Exercise it through a fake provider/context source in headless core tests.
3. Verify the same flow through the reference app.
4. Use a focused authorized live request only where fixtures cannot establish the result.
5. Record the decision and its evidence or limitation in the blueprint and onboarding gate; keep the UI simple.

## Boundaries

- AI-front is reusable across host applications. No game, engine, provider or frontend toolkit defines the core.
- The local browser host, JSON editor, simulated responses and debugging endpoints are test infrastructure only.
- No automatic inference on launch, setup checks or context editing. Retry is explicit.
- Provider-specific limitations belong with their adapters. Do not use missing commercial qualification as a reason to stop safe local validation.
- Existing engine bindings, mods and companion are legacy. Preserve evidence; do not continue polishing or shipping them as current AI-front implementations.
- Do not rename the repository or move old assets merely to match the product name.

## Later phases

Complete direct ChatGPT account qualification and investigate the official Copilot SDK against this project's local, private/open-source and downstream distribution scope. The [ChatGPT adapter guide](providers/chatgpt-sign-in.md) records the implemented route and current evidence; the OpenClaw report separates it from credential reuse and internal endpoints. No license or publishing decision is implied.

For a second frontend, a bounded VS Code host-model fixture can test the portable contracts without inference. A synthetic ACP peer can test session/content/cancellation and denied operations independently of any paid agent. Junie and Cursor remain promising provider leads with authentication, tool isolation and permitted-use gates; Amp's fallback billing needs particular care. See [new frontend options](research/new-frontend-options.md).

Qualify supported providers and platforms, decide native authentication, attachments and optional persistent history, then rebuild host integrations and prepare licensed distribution. Outreach remains deferred.
