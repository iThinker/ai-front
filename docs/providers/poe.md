# Poe

Reviewed: 2026-11-10. Scope: Sign in with Poe external applications. **Verdict: Conditional. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

Official OAuth with mandatory PKCE issues a user key for external clients; Poe points, including subscription or add-on points, fund requests rather than the original model provider’s plan. The external-client guide conflicts in scope with older API terms; commercial and reusable downstream SDK permission needs clarification.

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Resolve the API-terms conflict and callback/platform scope with Poe before implementation.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08. **Documented route:** Poe's [external application guide](https://creator.poe.com/docs/external-applications/external-application-guide) explicitly describes third-party clients querying models on a user's account. [Sign in with Poe](https://creator.poe.com/docs/external-applications/sign-in-with-poe) uses consent and authorization code with mandatory PKCE, without a client secret. The exchange issues a user-owned API key automatically: no user key copying or developer inference key is required. This authorizes inference, not just identity. [Existing Poe subscription points](https://creator.poe.com/docs/external-applications/openai-compatible-api) fund API calls; paid models require a subscription or add-on points. These are Poe points, not an underlying provider's separate subscription.

Potential standalone client: use a registered public client and secure external-browser PKCE flow; store the issued credential securely, support expiration and logout, and use direct HTTPS. Offer a dynamically refreshed [model catalog](https://creator.poe.com/api-reference/listModels), filter for text support, let the user select a model, and display available balance and usage where supported. The [Responses API](https://creator.poe.com/api-reference/createResponse) accepts messages and optional instructions, streaming, and an optional output limit; model is required, output limit otherwise uses the model default. Send bounded host context automatically under the product contract. Poe warns the credential makes the account's entire point balance available to queried bots. Verify per-model availability and quota errors; catalogue pricing can be missing.

This text API requires an app-owned chat UI, which receives the transcript. No supported Poe-hosted chat widget for embedding in Unity was found. Poe's [Embed API](https://creator.poe.com/docs/canvas-apps/poe-embed-api) instead runs HTML apps *inside Poe*. Mobile/native callback schemes, WebGL CORS, redirect registration, and commercial distribution need confirmation; no own backend or separate executable is implied by the PKCE examples, but each platform remains untested.

The [API terms](https://poe.com/api_terms) §§4a–b describe an on-Poe bot license and restrict supplying API access, while newer external-application documentation describes off-Poe clients. Ask Poe how those terms apply to a commercially distributed paid application and reusable SDK. [Official creator contact](https://creator.poe.com/docs/resources/how-to-contact-us) directs questions to Discord; no contact, login, or inference was made.
