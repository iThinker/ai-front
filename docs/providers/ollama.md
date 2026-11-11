# Ollama local models

Reviewed: 2026-11-10. Scope: Player-operated local server. **Verdict: Conditional. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

Local models use the user’s hardware, not a consumer cloud entitlement. A loopback server may serve cloud models; local-only identity and cloud disablement must be verified.

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Establish a reliable local-only signal, endpoint ownership and applicable model licenses before testing.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08. Research only; no personal configuration, model list, login, download or inference was accessed. An optional player-installed desktop server could serve native in-game chat using already available local models and the player's hardware; this is not access to a cloud-provider subscription and adds no SDK-vendor or game-developer inference account. It does not replace the no-required-helper baseline.

Ollama documents [model listing](https://docs.ollama.com/api/tags) at `GET /api/tags` and streaming [chat](https://docs.ollama.com/api/chat) at `POST /api/chat`. A host can send bounded host context as message content and render responses in-game. Discover available models and let the player select one; do not hardcode a model, download a model, send tools, execute model output, or silently start a cloud request. Cancellation, request size, malformed output, model availability and game-thread delivery need fixture and real-server verification.

**A loopback URL does not prove local inference.** Ollama supports cloud models through its app/CLI. Its [FAQ](https://docs.ollama.com/faq) documents disabling cloud features through `OLLAMA_NO_CLOUD=1` or server configuration; the player controls this setting. Its [cloud guide](https://docs.ollama.com/cloud) describes separate signed-in cloud use and a direct API-key route. Do not read credentials or require manual key entry. Cloud is a separate, explicitly selected option, never a local fallback; do not claim local-only operation unless the active server and selected model can be reliably verified as local. Investigate an authenticated capability or player-controlled local-only setup before implementation.

The server defaults to loopback, but endpoint ownership, other local processes, proxy handling, CORS, supported OS/runtime, privacy, model licenses and commercial multi-game distribution remain qualification work. Test first with an offline mock and, only with the owner's action, a user-installed local-only server and already downloaded model. No live use is authorized by this research.
