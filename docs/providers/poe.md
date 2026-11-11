# Poe

Reviewed: 2026-11-10. Scope: Sign in with Poe external applications. **Verdict: Conditional. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

Official OAuth with mandatory PKCE issues a user key for external clients; Poe points, including subscription or add-on points, fund requests rather than the original model provider’s plan. The external-client guide conflicts in scope with older API terms; commercial and reusable downstream SDK permission needs clarification.

OAuth is a public client with registered redirects and PKCE; secure the issued user key and support revocation. Models and streamed Responses are documented below, but native callback behavior, cancellation and key lifecycle remain untested. The key can expose the full point balance to bots; per-bot retention and tool behavior need review. The external application guide supports alternative clients, but the older API terms leave personal local, OSS, paid, hosted and independent SDK deployments unresolved.

- **Next check:** Resolve the API-terms conflict and callback/platform scope with Poe before implementation.
- **Reopen trigger:** Poe clarifies the external-client/API-terms conflict and confirms the intended paid and downstream SDK deployments.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08. **Documented route:** Poe's [external application guide](https://creator.poe.com/docs/external-applications/external-application-guide) explicitly describes third-party clients querying models on a user's account. [Sign in with Poe](https://creator.poe.com/docs/external-applications/sign-in-with-poe) uses consent and authorization code with mandatory PKCE, without a client secret. The exchange issues a user-owned API key automatically: no user key copying or developer inference key is required. This authorizes inference, not just identity. [Existing Poe subscription points](https://creator.poe.com/docs/external-applications/openai-compatible-api) fund API calls; paid models require a subscription or add-on points. These are Poe points, not an underlying provider's separate subscription.

Potential standalone client: use a registered public client and secure external-browser PKCE flow; store the issued credential securely, support expiration and logout, and use direct HTTPS. Offer a dynamically refreshed [model catalog](https://creator.poe.com/api-reference/listModels), filter for text support, let the user select a model, and display available balance and usage where supported. The [Responses API](https://creator.poe.com/api-reference/createResponse) accepts messages and optional instructions, streaming, and an optional output limit; model is required, output limit otherwise uses the model default. Send bounded host context automatically under the product contract. Poe warns the credential makes the account's entire point balance available to queried bots. Verify per-model availability and quota errors; catalogue pricing can be missing.

This text API requires an app-owned chat UI, which receives the transcript. No supported Poe-hosted chat widget for embedding in Unity was found. Poe's [Embed API](https://creator.poe.com/docs/canvas-apps/poe-embed-api) instead runs HTML apps *inside Poe*. Mobile/native callback schemes, WebGL CORS, redirect registration, and commercial distribution need confirmation; no own backend or separate executable is implied by the PKCE examples, but each platform remains untested.

The [API terms](https://poe.com/api_terms) §§4a–b describe an on-Poe bot license and restrict supplying API access, while newer external-application documentation describes off-Poe clients. Ask Poe how those terms apply to a commercially distributed paid application and reusable SDK. [Official creator contact](https://creator.poe.com/docs/resources/how-to-contact-us) directs questions to Discord; no contact, login, or inference was made.
