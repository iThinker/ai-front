# Muse

Reviewed: 2026-11-10. Scope: Unidentified Muse product. **Verdict: Unverified. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

Muse is ambiguous. [Meta Muse Code](https://dev.meta.ai/help/subscriptions/what-is-a-muse-code-subscription) is one possible product, not an established identification. Its subscription is restricted to its CLI and automatically connected credential; additional keys are separately metered. Its default Contributor mode permits training on submitted content. This coding-agent route does not establish general-chat entitlement.

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Obtain the intended provider URL; if Meta Muse Code, examine its CLI and SDK licensing and general-chat authorization before testing.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Meta Muse Code evidence

[Meta's subscription guide](https://dev.meta.ai/help/subscriptions/what-is-a-muse-code-subscription) describes a terminal coding agent and subscription restricted to its automatically connected CLI credential. Extra Model API keys use pay-as-you-go. [Meta's terms](https://dev.meta.ai/legal/terms-of-service) govern API access and restrict third-party key sharing and gateway use. [Muse Code configuration](https://dev.meta.ai/docs/muse-code/configuration) and [changelog](https://dev.meta.ai/docs/muse-code/changelog) show configuration, hooks, session protocol and an SDK; none establishes general-purpose subscription-backed inference or downstream redistribution rights. Subscription Contributor mode defaults to allowing training on prompts, files, context and output; confirm behavior and routing when disabled. OS/architecture, model discovery, streaming, cancellation and inherited tool isolation need inspection. No install, login, or inference was performed.
