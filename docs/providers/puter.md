# Puter.js

Reviewed: 2026-11-10. Scope: Puter.js user-pays cloud. **Verdict: Conditional. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

The user’s Puter account pays after its allowance; this is a separate cloud service, not another provider’s subscription. Browser/JS support and [user-pays documentation](https://docs.puter.com/user-pays-model/) do not settle all deployment permissions.

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Verify commercial downstream use, callback/origin requirements, routing and spending limits.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08. **Adjacent option, not existing model-provider subscription access.** Puter documents a [user-pays model](https://docs.puter.com/user-pays-model/): players sign in to Puter, use an allowance, then upgrade for more; the developer needs no inference key or server. [Chat](https://docs.puter.com/AI/chat/) calls can include messages and return model output for an app-owned UI. Bounded host context can be included in requests; inspect Puter's privacy terms and upstream routing before use. Puter may route among model providers and offers provider selection and fallback controls.

This spends the player's Puter allowance or paid Puter usage, not their existing ChatGPT, Claude, Gemini, or other provider's subscription. It is a third-party cloud service, even though no developer-operated backend is required. A free allowance is not a durable replacement for funded usage. The documented SDK is JavaScript/browser and Node, not a native Unity SDK. [Getting started](https://docs.puter.com/getting-started/) says local `file://` pages lack a usable app origin; embedded browser availability, authentication, origin, Unity platform support, commercial game terms, and store compatibility need written confirmation and testing. No ready-made Unity chat UI was found. No login or inference was performed.
