# Grok / xAI

Reviewed: 2026-11-10. Scope: Grok consumer subscription. **Verdict: Unverified. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

No public delegated consumer-subscription inference route was established from the Grok and xAI developer documentation. The key-based developer API is a separate paid entitlement and conflicts with the no-manual-key/shared-billing boundary.

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Confirm whether xAI publishes account authorization for third-party general chat and whether each deployment is eligible.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08.

- **Consumer integration:** No documented consumer Grok subscription OAuth for third-party game inference was established. Do not assume a consumer subscription grants API usage.
- **API alternative:** The developer API uses a bearer API key at `https://api.x.ai`; its API offers Responses, models, and other endpoints. Model access varies by team and region; query available models and validate their capabilities instead of assuming a fixed default. API usage has separate published pricing. [API reference](https://docs.x.ai/developers/rest-api-reference/inference), [pricing and availability](https://docs.x.ai/developers/pricing).
- **Discovery and settings:** `GET https://api.x.ai/v1/language-models` lists language models available to the API key, including modalities and aliases; `GET /v1/models` includes other model types. Select a returned model and use `POST /v1/responses`; output and sampling controls can be omitted to use provider defaults. Check returned capability metadata before using model-specific options. If discovery or access fails, report it and use the website fallback, without inventing an ID or setting. [Model endpoints](https://docs.x.ai/developers/rest-api-reference/inference/models), [Responses](https://docs.x.ai/developers/rest-api-reference/inference/responses), [output settings](https://docs.x.ai/developers/model-capabilities/text/best-practices).
- **Capabilities:** Text models support SSE streaming. Responses is recommended; model reasoning and conversation continuity have provider-specific requirements. Built-in tools and custom function calls are supported subject to model access. Local stream termination does not establish server cancellation or charge behavior. [Streaming](https://docs.x.ai/developers/model-capabilities/text/streaming), [best practices](https://docs.x.ai/developers/model-capabilities/text/best-practices), [tools](https://docs.x.ai/developers/tools/overview).
- **Credentials/platforms:** API keys are secrets, not a safe embedded game-wide credential. Target-platform and commercial distribution rights need review.
- **Fallback:** Open [Grok](https://grok.com/) separately.
