# Grok / xAI

Reviewed: 2026-11-10. Scope: Grok consumer subscription. **Verdict: Unverified. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

No public delegated consumer-subscription inference route was established from the Grok and xAI developer documentation. The documented key-based developer API has its own billing and conflicts with the no-manual-key/shared-billing boundary; this does not describe every bundled entitlement.

Developer API uses bearer keys, model discovery and streaming Responses as detailed below. Consumer OAuth, reconnect and account quotas are unknown. API tool execution and retention must be evaluated separately from consumer privacy settings; native HTTPS support does not establish distributed-client permission. Personal local, OSS, paid, hosted and downstream consumer-plan rights remain unverified.

- **Next check:** Confirm whether xAI publishes account authorization for third-party general chat and whether each deployment is eligible.
- **Reopen trigger:** xAI publishes a third-party consumer-plan inference grant with billing and deployment terms.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Cursor and The X Subscription

[Cursor’s X Subscription overview](https://prod.cursor.com/help/the-x-subscription/overview) documents a shared weekly included Grok/Cursor usage pool and individual or team workspace billing. This is a distinct Cursor route, not a direct Grok consumer OAuth grant; see the [Cursor assessment](cursor.md) for client/workload qualification. Third-party models in Cursor use prepaid credits from first use. Workspace payer, automatic top-ups, model routing and generic-app hosting must be assessed separately. Switching eligible accounts is optional and permanent, so this research does not recommend switching.

## Existing route evidence

Checked 2026-11-08.

- **Consumer integration:** No documented consumer Grok subscription OAuth for third-party game inference was established. Do not assume a consumer subscription grants API usage.
- **API alternative:** The developer API uses a bearer API key at `https://api.x.ai`; its API offers Responses, models, and other endpoints. Model access varies by team and region; query available models and validate their capabilities instead of assuming a fixed default. API usage has separate published pricing. [API reference](https://docs.x.ai/developers/rest-api-reference/inference), [pricing and availability](https://docs.x.ai/developers/pricing).
- **Discovery and settings:** `GET https://api.x.ai/v1/language-models` lists language models available to the API key, including modalities and aliases; `GET /v1/models` includes other model types. Select a returned model and use `POST /v1/responses`; output and sampling controls can be omitted to use provider defaults. Check returned capability metadata before using model-specific options. If discovery or access fails, report it and use the website fallback, without inventing an ID or setting. [Model endpoints](https://docs.x.ai/developers/rest-api-reference/inference/models), [Responses](https://docs.x.ai/developers/rest-api-reference/inference/responses), [output settings](https://docs.x.ai/developers/model-capabilities/text/best-practices).
- **Capabilities:** Text models support SSE streaming. Responses is recommended; model reasoning and conversation continuity have provider-specific requirements. Built-in tools and custom function calls are supported subject to model access. Local stream termination does not establish server cancellation or charge behavior. [Streaming](https://docs.x.ai/developers/model-capabilities/text/streaming), [best practices](https://docs.x.ai/developers/model-capabilities/text/best-practices), [tools](https://docs.x.ai/developers/tools/overview).
- **Credentials/platforms:** API keys are secrets, not a safe embedded game-wide credential. Target-platform and commercial distribution rights need review.
- **Fallback:** Open [Grok](https://grok.com/) separately.
