# Grok / xAI

Checked 2026-11-08.

- **Consumer integration:** No documented consumer Grok subscription OAuth for third-party game inference was established. Do not assume a consumer subscription grants API usage.
- **API alternative:** The developer API uses a bearer API key at `https://api.x.ai`; its API offers Responses, models, and other endpoints. Model access varies by team and region; query available models and validate their capabilities instead of assuming a fixed default. API usage has separate published pricing. [API reference](https://docs.x.ai/developers/rest-api-reference/inference), [pricing and availability](https://docs.x.ai/developers/pricing).
- **Capabilities:** Text models support SSE streaming. Responses is recommended; model reasoning and conversation continuity have provider-specific requirements. Built-in tools and custom function calls are supported subject to model access. Local stream termination does not establish server cancellation or charge behavior. [Streaming](https://docs.x.ai/developers/model-capabilities/text/streaming), [best practices](https://docs.x.ai/developers/model-capabilities/text/best-practices), [tools](https://docs.x.ai/developers/tools/overview).
- **Credentials/platforms:** API keys are secrets, not a safe embedded game-wide credential. Target-platform and commercial distribution rights need review.
- **Fallback:** Open [Grok](https://grok.com/) separately.
