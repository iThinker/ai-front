# Cursor account, CLI and SDK

Reviewed: 2026-11-10. Verdict: **candidate** personal-user-funded local SDK route, conditional on workload/isolation; **unverified** general distributed AI-front. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Permission and verdict |
| --- | --- | --- |
| Official CLI browser login | User's Cursor plan and relevant pool | Conditional local client route |
| TypeScript SDK browser login | Internally issued user key; user's plan/pools | Candidate account-funded route; no manual-key requirement |
| Service-account key | Owning team's plan | Shared-team billing mismatches the personal default |

The [SDK's Usage and billing section](https://prod.cursor.com/docs/sdk/typescript) explicitly applies IDE/Cloud-Agent pricing, pools and Privacy Mode to SDK runs; user keys bill the user's plan. Browser `Cursor.auth.login()` mints/stores the key internally. Node 22.13+ and per-platform dependencies are required; actual architectures/version, protected storage, refresh/revocation and account isolation remain untested. Model discovery is account/team-specific.

## Funding and limits

[Pricing](https://prod.cursor.com/help/account-and-billing/pricing) and [shared-workspace overview](https://prod.cursor.com/help/the-x-subscription/overview) describe paid X Subscription weekly Cursor/Grok pools; legacy plans differ. Free offers limited core usage, but exact free SDK eligibility is untested. Router is documented across CLI/SDK; that does not grant every tier every mode.

[Usage rules](https://prod.cursor.com/help/models-and-usage/usage-limits) clarify: Cursor models and Auto **Cost** consume included pools; Teams/Enterprise Balance/Intelligence use the actual model's applicable pool, with third-party models using prepaid credits on current plans. Named third-party subagents can charge separately even under a Cursor-model parent. The SDK's broad statement that all Auto modes bill list price is less precise; list price alone does **not** establish separate API billing.

[Overage controls](https://prod.cursor.com/help/account-and-billing/overages) document auto-top-up off by default, stopping after pools plus existing credit exhaust; legacy on-demand can be disabled. Existing prepaid credit remains spendable. Spend-limit enforcement can lag. **Inference:** no top-up/credit plus included-model selection is promising, but cannot be called proven subscription-only until child routing and actual account/workspace controls are inspected.

## Permission and integration

[Terms](https://cursor.com/terms-of-service) (2026-09-03) govern coding services; official SDK examples include embedded agents, not blanket approval for arbitrary general-chat hosts. Personal local, OSS/private/free, paid, remote and downstream publishers remain separately unqualified.

[Headless output](https://prod.cursor.com/docs/cli/headless) supports JSON deltas. [Permissions](https://prod.cursor.com/docs/cli/reference/permissions) include file/shell/global/project configuration; SDK custom prompts retain tools/rules/skills. Isolation, privacy settings and bounded context/history, terminal errors, cancel and rich/plain normalization need [onboarding](../spec/provider-onboarding.md) evidence.

- **Next check:** inspect account-funded SDK auth, model/child-routing and no-credit controls without inference.
- **Reopen trigger:** approved workload/distribution and verified billing/tool isolation.
- **Owner action:** optional free personal account for the [SDK authentication/catalog check](../testing/provider-owner-checks.md#cursor-owner-steps). No purchase, prepaid credit, account merge or inference request; a free account's effective capabilities still need observation.

The owner subsequently registered, and the [official CLI was installed and inspected](../testing/cursor-installation.md) without authentication or inference. `cursor-agent login` authenticates that client. The SDK documents a separate `Cursor.auth.login()` store and explicitly does not import local app credentials; CLI/desktop sign-in must not be reported as SDK authentication. Neither route is yet integrated in the reference app.
