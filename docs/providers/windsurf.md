# Windsurf / Devin Desktop account access

Reviewed: 2026-11-10. Verdict: **unverified** public personal-entitlement frontend route. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Verdict |
| --- | --- | --- |
| Official desktop/editor account | User or organization plan | Own-client access; not independent frontend authorization |
| Enterprise/admin APIs | Organization account | Not established as a consumer inference API |
| Unofficial protocol/token bridge | Consumer credentials | No approved route established; do not implement a workaround |

The official [Windsurf usage URL](https://docs.windsurf.com/windsurf/accounts/usage) currently redirects to **Devin Desktop** documentation. It describes Free/Pro/Max/Teams/Enterprise, usage-based self-serve plans and no current paid-plan free trial. [Windsurf's terms link](https://windsurf.com/terms-of-service-individual) redirects to [Cognition platform terms](https://cognition.com/legal/platform-terms-of-service). The platform terms §§2.1–2.3 limit access to internal purposes/authorized users and nontransferable, nonsublicensable rights; §3.3 permits training with paid-tier opt-out. These are concrete distribution/privacy gates, not an approved general-client grant. Older Windsurf credit counts cannot qualify the current product.

## Integration and constraints

Public account/usage and legal documentation checked here did not establish an app-specific delegated consumer inference flow for AI-front. No official CLI/SDK consumer-plan transport was verified. This is absence of sufficient evidence, not proof that a partnership is impossible. Personal local frontend, OSS/private/free integration, paid distribution, remote hosting and downstream SDK permission remain separate unknowns. Neither installing an editor nor owning its plan resolves them.

Account login belongs to the official client. Third-party registration, inference consent, protected credentials, refresh/revocation and multi-account isolation are unestablished. Exact native OS/architecture support, installed version and client redistribution license need selected-product review; desktop availability does not imply mobile/browser/console embedding.

Model choices, included usage and on-demand billing depend on current account and plan. An enforceable included-only boundary has not been demonstrated. Cascade-style file/shell/context features and inherited extensions/configuration need effective isolation; privacy, training, retention and telemetry must be taken from the applicable current product/plan. No assistant-only extraction, bounded context/history, streaming terminal-error or cancellation evidence exists here. Any future adapter must pass the [onboarding gate](../spec/provider-onboarding.md) and common response pipeline.

- **Next check:** find an official current consumer-plan CLI/SDK/API and applicable integration terms before installing anything.
- **Reopen trigger:** published or written independent-client authorization with identified payer and no-secret authentication.
- **Owner action:** none. An editor install/account would prove only official-client onboarding and would not answer the missing route question.
