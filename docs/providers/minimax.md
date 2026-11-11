# MiniMax Code / Token Plan / API

Reviewed: 2026-11-10. Verdict: **unverified** delegated general AI-front; **mismatch** manual Subscription Key setup. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Verdict |
| --- | --- | --- |
| MiniMax Code / Token Plan | Personal or team subscription and credit balance | Conditional own-product route; independent frontend permission unverified |
| Subscription Key in approved tools | User's included plan resources | Potentially correct payer, but manual-key onboarding mismatch |
| Standard API key | Pay-as-you-go account | Separate API entitlement, not consumer-plan inclusion |

[Paid Services Agreement](https://platform.minimax.io/protocol/paid-agreement) §§2.8, 5 describes Token Plans for designated developer, coding, agent and other workflows, with eligible multimodal resources. Subscription Keys and ordinary API keys are explicitly separate. Do not reduce this to “all keys are API billing,” or infer that any compatible endpoint permits any workload. The [M Plan page](https://www.minimax.io/m-plan) and account-specific purchase/service rules must establish actual eligibility.

## Integration and constraints

[Billing migration](https://code.minimax.io/doc/en/billing-upgrade-en.html) now unifies Agent/Open Platform credits and permits Token Plans in MiniMax Code. Code spends plan quota first, then credits for exhaustion or excluded features. Some migrated plans auto-renew. Historical consumer-vs-coding separation therefore needs account-specific rechecking; do not assert all consumer plans remain isolated. This is still not evidence of approved AI-front account authorization or zero fallback costs.

No documented public app-specific account flow for a custom general-chat frontend was established. Own-client login is not permission to copy its tokens. App registration, consent, refresh/revocation, credential protection and multiple-account isolation remain unknown. Personal local use, OSS/private/free redistribution, paid applications, remote hosting and unrelated downstream publishers each need explicit scope under applicable general and service terms.

Model discovery/context/history, streamed assistant-only output, terminal failures, cancellation and rich/plain/intentional-JSON behavior remain untested under the [onboarding gate](../spec/provider-onboarding.md). MiniMax Code's runtime/architecture/client licensing, tools/hooks/MCP/config isolation and retention/training/telemetry are also unresolved. A broad multimodal plan is not a portable transport or a safe tool boundary.

- **Next check:** establish a supported account login for independent interactive clients and whether plan-only usage can stop before credits.
- **Reopen trigger:** approved no-secret account route, designated general workload and enforceable no-credit fallback for the deployment.
- **Owner action:** none; no plan purchase. Existing subscriber migration details may help later but are not authorization to test inference.
