# Gemini / Google

Checked 2026-11-08.

- **Consumer integration:** A Google/Gemini consumer subscription authorization flow for third-party game inference was not established. Google account sign-in alone does not establish Gemini API entitlement.
- **API alternative:** Gemini API uses project credentials and its own free/paid tiers and billing. Select from the models list and verify supported generation methods and access for the project. [API keys](https://ai.google.dev/gemini-api/docs/api-key), [billing](https://ai.google.dev/gemini-api/docs/billing), [models API](https://ai.google.dev/api/models).
- **Capabilities:** `generativelanguage.googleapis.com` provides `generateContent` and `streamGenerateContent`; send conversation contents for multi-turn generation. Function calling is supported, subject to model and API capabilities. The provider's current SDK and endpoint version should be selected during implementation. Server cancellation and billing on disconnect are unverified. [Content API](https://ai.google.dev/api/generate-content).
- **Credentials/platforms:** Google explicitly says not to expose API keys in production client-side web or mobile apps and recommends a backend proxy. Never embed a shared developer key in a distributed Unity game. Evaluate other targets and terms separately. [API key security](https://ai.google.dev/gemini-api/docs/api-key).
- **Fallback:** Open [Gemini](https://gemini.google.com/) separately. Distribution permission and subscriber entitlement remain unverified.
