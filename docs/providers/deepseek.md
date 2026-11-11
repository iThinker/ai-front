# DeepSeek

Reviewed: 2026-11-10. Scope: DeepSeek consumer chat. **Verdict: Unverified. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

No public delegated consumer chat inference route was established in DeepSeek chat or developer documentation. The separately priced API requires a key and is a mismatch for this product.

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Find an official user-account inference grant and clarify billing and distribution.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08.

- **Consumer integration:** No documented consumer-account OAuth flow for third-party game inference was established. Do not assume the chat service account or subscription grants API access.
- **API alternative:** The official API uses an API key and OpenAI-compatible interface at `https://api.deepseek.com`, with separately published model pricing. Explicitly select a currently supported model and check availability; model aliases and underlying models can change. [First API call](https://api-docs.deepseek.com/), [models and pricing](https://api-docs.deepseek.com/quick_start/pricing/).
- **Discovery and settings:** `GET https://api.deepseek.com/models` lists IDs and may include output limits, modalities, effort levels and protocol capabilities. For `POST /chat/completions`, `max_tokens` is optional; its provider default depends on thinking mode and effort. Omit optional tuning unless explicitly chosen and supported, and do not treat a maximum as the desired budget. Metadata can be absent; if discovery or access fails, report it and use the website fallback rather than inventing a model. [Models endpoint](https://api-docs.deepseek.com/api/list-models/), [chat completion parameters](https://api-docs.deepseek.com/api/create-chat-completion/).
- **Capabilities:** The first-call documentation demonstrates chat completions and streaming; current model pricing lists supported features including tool use. Send required history for multi-turn requests and validate the selected model's capability. Provider-side cancellation and charges after disconnect are unverified. [First API call](https://api-docs.deepseek.com/), [models and pricing](https://api-docs.deepseek.com/quick_start/pricing/).
- **Credentials/platforms:** A distributed client cannot keep a shared API key secret. Platform support, terms, privacy and commercial distribution rights need review.
- **Fallback:** Open [DeepSeek Chat](https://chat.deepseek.com/) separately.
