# Hugging Face Inference Providers

Reviewed: 2026-11-10. Scope: Inference Providers OAuth. **Verdict: Conditional. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

Public-app OAuth advertises inference scope, while routed usage uses Hugging Face credits and possible pay-as-you-go, not an underlying model provider subscription. [Pricing](https://huggingface.co/docs/inference-providers/pricing) currently lists $0.10 monthly free-tier credit, subject to change, and $2 for PRO; this corrects the earlier no-free-credit claim.

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Verify OAuth token acceptance by the router, personal billing and spend limits, and distributed commercial use.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08. **Conditional candidate: limited PRO compute credit, third-party aggregation.** [OAuth](https://huggingface.co/docs/hub/oauth) documents secretless public apps using PKCE or device code and an `inference-api` scope to make Inference Providers requests on a user's behalf. Device authorization does not need a callback; PKCE redirect URIs must be registered, with a loopback port exception. [Chat completions](https://huggingface.co/docs/inference-providers/index) support direct HTTP and an app-owned UI. The inference service routes through Hugging Face to external providers, not the player's separate ChatGPT or Claude subscriptions.

[Current pricing](https://huggingface.co/docs/inference-providers/pricing) lists $2 per month in general compute credits for PRO, shared across eligible services; free users have a $0.10 monthly credit, subject to change, and must purchase credits for additional usage. Beyond the allowance, pay-as-you-go can charge the Hugging Face account. Routing with a custom provider key has different billing and does not use the included credits. Confirm whether a user OAuth access token with `inference-api` is accepted at the chat router and charged to the authorizing personal account under all configurations; documentation describes the scope and billing separately. No player login, inference or purchase was performed.

Before implementation, obtain written confirmation of commercial distribution, one SDK embedded across independent games, app registration and consent branding, applicable platforms and spend controls. Verify model licensing, account-specific charges, callback handling and WebGL CORS. No provider-hosted Unity chat UI is established. Apply the product’s automatic bounded host-context contract.
