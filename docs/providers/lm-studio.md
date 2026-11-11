# LM Studio local models

Reviewed: 2026-11-10. Scope: Player-operated local server. **Verdict: Conditional. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

Local models use the user’s hardware, not a consumer cloud entitlement. LM Link can route to another device; a loopback URL alone does not prove local execution.

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Confirm local origin, endpoint protection, app terms and model licenses before testing.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08. Research only; no personal configuration, model list, login, download or inference was accessed. Player-installed LM Studio can run downloaded models on the player's hardware, without an SDK-vendor or game-developer inference account. It is not access to a cloud subscription and is an optional desktop mode, not a required SDK dependency.

The [server documentation](https://lmstudio.ai/docs/developer/core/server) describes a player-started local server, with [OpenAI-compatible model listing and chat endpoints](https://lmstudio.ai/docs/developer/openai-compat). The [lms CLI](https://lmstudio.ai/docs/cli) can list locally installed or loaded models and control the server. Select an available text model dynamically; no bundled model name or automatic download. An in-game client can include bounded host context in messages, use streaming, and supply no tools or agent shell. Test cancellation, limits, main-thread callbacks and errors using fixtures before owner-performed local verification.

[Offline operation](https://lmstudio.ai/docs/app/offline) is documented for downloaded local models, but localhost alone is insufficient proof of on-device execution: [LM Link](https://lmstudio.ai/docs/lmlink/basics/faq) can route a local endpoint to a remote device. [Bionic cloud](https://lmstudio.ai/docs/bionic/models) uses separate account credits; this does not establish cloud access via these API endpoints. Treat remote or cloud routing as a separate explicit choice, never a silent fallback; confirm a reliable local-model/origin signal before claiming local-only inference.

[App terms](https://lmstudio.ai/app-terms) permit personal or internal business use and published interfaces, with redistribution and other restrictions. Confirm how independent commercial games and a reusable SDK may connect to a player-installed app; also verify model licenses, server authentication, endpoint ownership and platform requirements. Do not distribute the app or retrieve player credentials. Only the owner can install/start it or download a model.
