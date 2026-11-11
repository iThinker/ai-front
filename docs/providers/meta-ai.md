# Meta AI and Meta Model API

Reviewed: 2026-11-10. Scope: Meta AI consumer assistant and separately offered Model API. **Verdict: unverified consumer route; developer API mismatch. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

No public delegated consumer Meta AI subscription inference route was established in Meta's developer documentation. [Meta AI Connectors](https://dev.meta.ai/products/connectors) allow Meta AI to call an external service, not an external frontend to spend a consumer plan. Lack of a published route is not proof of prohibition.

The separate [Meta Model API terms](https://dev.meta.ai/legal/terms-of-service) (updated October 9, 2026) describe API keys, integrated products and restrictions on providing standalone or gateway access. [API billing](https://dev.meta.ai/help/billing/api-bill) is token-based. Key transfer and payer restrictions need review; a manual user key or developer-funded key does not fit AI-front. Terms permit some integrated products but do not establish independent SDK distribution or consumer-plan entitlement. Separate model licenses apply to self-hosted weights, which use the user's hardware and are not a consumer subscription.

Authentication, account scope and protected credential lifecycle for a consumer grant are unknown. For the API, model discovery, streaming completion, errors and cancellation require qualification. Meta's terms say Contributor Services content may train models and prohibit sensitive or confidential inputs there; the standard tier and third-party hosting have distinct terms. Tool access, retention and regional eligibility must be checked per route. Personal local, OSS, private/free, paid, hosted and downstream SDK permissions are unknown for the desired route. No login or inference was performed.

- **Next check:** Locate a documented user-authorized consumer route and determine its payer and deployment rights; review [onboarding](../spec/provider-onboarding.md) if found.
- **Reopen trigger:** Official consumer inference authorization or a relevant written grant.
- **Owner action:** None; do not buy API access to resolve permission questions.
