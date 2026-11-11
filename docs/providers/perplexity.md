# Perplexity

Reviewed: 2026-11-10. Scope: Perplexity consumer plans. **Verdict: Unverified. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

No public delegated consumer-plan inference route was established in the plan and developer documentation. The API is a separate pay-as-you-go credit product, with possible auto top-off, not the consumer plan.

**Deployment and integration qualification:** Personal local, open-source, private/free, paid, remote/hosted and unrelated downstream SDK use are individually unverified unless stated below; an API description alone is not a distribution grant. Before implementation establish authentication and protected credential lifecycle, platform and licensing, model discovery and bounded history, streaming terminal errors and cancellation, tool/hook isolation, privacy/retention and quota/fallback ownership under the [onboarding gate](../spec/provider-onboarding.md). No install, login or inference was performed in this review.

- **Next check:** Check for an official user-authorized plan route and applicable distribution permissions.
- **Reopen trigger:** Official route, revised terms or written authorization resolving the stated blocker.
- **Owner action:** None now; no paid plan or live test is authorized by this research.

## Existing route evidence

Checked 2026-11-08. No public supported route was found for a third-party Unity game to invoke inference using a player's consumer Perplexity subscription. The [plan comparison](https://www.perplexity.ai/help-center/en/articles/11187416-which-perplexity-subscription-plan-is-right-for-you) separates consumer plans from the pay-as-you-go developer API, funded by API credits. Consumer sign-in or web chat alone does not establish delegated inference access, an embeddable UI, permission to push game context, or commercial game eligibility. An API-funded integration would not meet the stated requirement. No login or inference was performed.

Ask [Perplexity support](https://www.perplexity.ai/help-center/en/articles/11187416-which-perplexity-subscription-plan-is-right-for-you) about subscription-backed third-party OAuth inference, native Unity distribution, and context handling; its official plan page lists support@perplexity.ai.
