# AI-front product brief

This repository collects research and guidance for developers embedding an AI frontend in their application or product using the user's own subscription or entitlement. AI-front names that reusable frontend concept; neither AI-front nor the embedding developer funds inference. Unity and Godot are active native reference frontends that validate the blueprint. The owner reopened Unreal/Roblox investigation and store preparation on 2026-11-15; the existing Unreal implementation and other game/mod experiments remain historical until migrated and qualified.

Current work: maintain the native Unity/Godot references delivered from the portable [implementation blueprint](spec/README.md), assess the [next engine targets](engines/expansion.md), prepare [publishing accounts and release gates](release/publishing.md), address scoped gaps within the [engine qualification limits](testing/engine-e2e.md), and maintain the [research framework](research/provider-framework.md) and [provider dossiers](providers/README.md). Document allowed, conditional, restricted and unusable routes, including why a verdict might change. Keep permission, payer and technical evidence separate. The standalone test app validates selected contracts; its layout and stack do not define every frontend. Context editing, fixtures and its local web host are development extras. Reuse established evidence and keep outreach deferred.

## Reference frontend experience

1. A single button opens AI-front. A valid saved setup leads to chat. Missing or invalid setup leads to provider selection.
2. Provider selection presents all supported providers with a name and icon. Selecting the already active provider resumes its chat without repeating setup or changing the session. Choosing another opens concise, method-appropriate setup instructions and confirmation. Installed-client setup detects existing clients where possible, distinguishes detected paths from suggestions and explains custom locations.
3. Confirming a usable provider setup leads to chat. Authentication remains with the approved provider client or flow; AI-front does not ask users to paste secrets.
4. Chat has a composer, conversation view, Send/Stop, Settings and a waiting indicator. Errors appear inline and can be retried explicitly. Attachments appear only when the host and adapter support them.
5. Settings leads to provider selection and explicit account/client setup management. Saved connected accounts can open chat without another browser sign-in; reconnect and adding an account remain separate actions. Browsing setup does not replace the current provider until confirmation.
6. Host context is automatic. Prepare bounded read-only context on open and include a fresh snapshot with messages. Users do not review JSON or approve schemas. The context editor belongs only to the test app.
7. Providers deliver normalized assistant content with a readable plain-text fallback. Render supported formatting safely, extract recognized response envelopes and preserve intentional JSON/code. These rules apply through the common pipeline to every provider and frontend.

## Product boundaries

- No required AI-front-operated inference relay, shared billable key or manual user API-key entry. Desktop adapters may use installed official clients or an approved browser-account flow; neither setup method is universal. The test app's loopback web host is test infrastructure, not the production architecture.
- Native engine plugins use the engine's runtime and UI. They do not embed the test app or require a separately installed/bundled AI-front .NET runtime or worker executable. Unity may load compatible managed libraries in its own runtime; standard Godot uses native GDScript ports. An optional official provider CLI is distinct from an AI-front deployment dependency.
- A provider-designated **public, non-billable client identifier** may ship for attribution or approved native authentication. It must not grant billing, administrative or confidential-client privileges.
- OAuth can issue a user credential internally. The decisive questions are whose entitlement it authorizes, who can incur charges, and whether the provider permits this distributed SDK use.
- Prefer direct personal-provider integration. An intermediary or aggregator is not a default workaround; evaluate it separately, including whether it requires a new account or credits rather than the player's existing provider plan.
- Provider qualification covers many unrelated applications, permitted UI/authentication, quota ownership and distribution. One application's approval does not automatically cover every embedding host.
- The host selects bounded read-only state. Closing AI-front stops capture and active work. Failed or invalid capture never falls back to stale state. No automatic provider calls are made merely by opening UI or editing context.
- Credentials stay with the provider's approved authentication mechanism and are absent from view state, context, logs and saved frontend configuration. The frontend necessarily renders message text; do not promise protection against a host inspecting its own process memory.
- Features stay provider-neutral. Each provider has a separate adapter and documentation. Frontends share interaction and lifecycle contracts while choosing native rendering and host integration.
- Model choices come from provider capabilities or supported defaults, not bundled model names. Missing entitlement or platform support produces an honest unavailable state, not a silent billable fallback.

## What does not count as completion

Opening a provider website, running a fixture or compiling an adapter is not a verified personal-account integration. Keep architecture decisions, implemented behavior, offline tests and live-account evidence distinct. A working test app does not qualify every future frontend or platform.

The earlier companion, Unreal binding and game mods are retained as legacy evidence. Unity/Godot replacements follow this brief and the AI-front spec; their obsolete consent-based interfaces are not the target design. [Progress](PROGRESS.md) records the active work.

The test app reuses existing CLI adapters through an AI-front bridge. Their [provider-specific limitations](providers/README.md) still apply; the pivot does not establish new distribution rights or billing guarantees.
