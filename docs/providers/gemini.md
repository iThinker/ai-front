# Gemini / Google

Reviewed: 2026-11-10. **Verdict: Unverified consumer-account frontend; API is an entitlement mismatch.** Technical evidence: **docs only; see linked route evidence**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | Google AI subscription/account identity does not establish Gemini Developer API billing entitlement. API free/paid project quotas are separate. |
| Deployment/workload | Consumer personal-local/OSS/private-free/paid/remote/downstream embedding permission not established. Gemini API terms (effective 2026-03-23) separately restrict API use to professional/business developers, ages 18+, supported regions; paid services required for clients available in EEA/Switzerland/UK. Do not apply Antigravity clause 6 universally to this distinct API. |
| Primary permission source | [Gemini API Additional Terms](https://ai.google.dev/gemini-api/terms); reviewed today, not a legal approval. |

## Integration and constraints

API auth, model listing, streaming and client-key restrictions retained below; no installed/native/live adapter evidence. Unpaid/paid data use differ under API terms; evaluate exact tier before sending private host state. For any new adapter use the [onboarding gate](../spec/provider-onboarding.md) and [shared normalization/plain fallback](../spec/content.md); runtime availability does not establish permission.

## Evidence and next check

- **Next check:** Locate an official delegated consumer-plan route, or explicitly reassess whether a separately billed project is acceptable for another product.
- **Reopen trigger:** Published consumer inference authorization and documented payer/limits.
- **Owner action:** None; do not install or register a paid project to answer entitlement.

## Retained route details and evidence

Checked 2026-11-08.

- **Consumer integration:** A Google/Gemini consumer subscription authorization flow for third-party game inference was not established. Google account sign-in alone does not establish Gemini API entitlement.
- **API alternative:** Gemini API uses project credentials and its own free/paid tiers and billing. Select from the models list and verify supported generation methods and access for the project. [API keys](https://ai.google.dev/gemini-api/docs/api-key), [billing](https://ai.google.dev/gemini-api/docs/billing), [models API](https://ai.google.dev/api/models).
- **Discovery and settings:** `GET https://generativelanguage.googleapis.com/v1beta/models` returns paginated model metadata, including supported generation methods and output limits. Filter for the requested method and let the gamer choose a returned model. `maxOutputTokens`, sampling, and thinking configuration are optional and have model-dependent defaults; omit them unless explicitly chosen and supported. If discovery or access fails, report it and use the website fallback rather than guessing a model. [Models](https://ai.google.dev/api/models), [generation configuration](https://ai.google.dev/api/generate-content).
- **Capabilities:** `generativelanguage.googleapis.com` provides `generateContent` and `streamGenerateContent`; send conversation contents for multi-turn generation. Function calling is supported, subject to model and API capabilities. The provider's current SDK and endpoint version should be selected during implementation. Server cancellation and billing on disconnect are unverified. [Content API](https://ai.google.dev/api/generate-content).
- **Credentials/platforms:** Google explicitly says not to expose API keys in production client-side web or mobile apps and recommends a backend proxy. Never embed a shared developer key in a distributed Unity game. Evaluate other targets and terms separately. [API key security](https://ai.google.dev/gemini-api/docs/api-key).
- **Fallback:** Open [Gemini](https://gemini.google.com/) separately. Distribution permission and subscriber entitlement remain unverified.
