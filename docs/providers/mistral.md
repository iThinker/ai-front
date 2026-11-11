# Mistral / Le Chat

Reviewed: 2026-11-10. Scope: Vibe consumer subscription. **Verdict: Unverified. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

No public delegated consumer-plan inference route was established in Vibe and Studio documentation. API credits are separate from subscriptions; a manual or developer-funded API key is a mismatch. Le Chat has been renamed [Vibe](https://help.mistral.ai/en/articles/682992-le-chat-is-now-vibe).

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Check for an official user-authorized Vibe inference route and deployment permissions.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08. No public supported route was found for a Unity game to invoke inference against the player's Le Chat subscription, or a supported embeddable consumer chat UI with pushed game context. Mistral's [refund policy](https://help.mistral.ai/en/articles/568728-refund-policy-eligibility-timing-and-how-it-works) says prepaid API credits are separate from subscriptions; a developer-funded Studio API integration does not establish subscription entitlement. Consumer sign-in alone does not authorize third-party inference. Commercial game eligibility and standalone client support remain unverified. No login or inference was performed.

Contact [Mistral support](https://help.mistral.ai/en/articles/347458-how-do-i-contact-support) for an authoritative answer about subscription-backed OAuth, embedded game chat, consent, and commercial distribution.
