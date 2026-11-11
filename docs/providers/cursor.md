# Cursor account, CLI and SDK

Reviewed: 2026-11-10. Verdict: **conditional** for personal local investigation; **unverified** for general distributed AI-front. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Permission and verdict |
| --- | --- | --- |
| Official CLI browser login | User's Cursor account; current included pool and separately charged models differ | Conditional local client route; general chat and downstream host rights unresolved |
| Official TypeScript SDK browser login | Internally issued user key; exact included-plan eligibility unresolved | Conditional authentication route, not manual-key mismatch; billing gate remains |
| Service-account/key setup | Key's user/team pays | Manual entry/shared team billing mismatches the intended onboarding |

[Current pricing](https://cursor.com/docs/models-and-pricing) describes X Subscription plans with a weekly Cursor/Grok pool, separate prepaid third-party models, and different legacy plans. Do not reuse old Pro quota assumptions. Free is limited; confirm CLI/SDK eligibility and disabled top-up before account testing. [Terms](https://cursor.com/terms-of-service) (updated 2026-09-03) and [pricing policy](https://cursor.com/en-US/terms/pricing) govern service access; an official SDK is not blanket authorization for every publisher's general-purpose frontend. Personal local, OSS, private/free, paid, remote and downstream-library distribution require separate qualification; none was release-qualified here.

## Integration and constraints

[CLI authentication](https://prod.cursor.com/docs/cli/reference/authentication) provides browser login/status/logout and local credential storage. [SDK authentication](https://prod.cursor.com/docs/sdk/typescript) additionally documents `Cursor.auth.login()` minting a user key internally and account/team model discovery. SDK Auto routing bills at the selected model's list price; subscription-pool applicability must be established. Account selection, refresh/revocation, protected storage and concurrent connections need inspection.

[Headless CLI](https://prod.cursor.com/docs/cli/headless) supplies streamed JSON and partial deltas. Its assistant/delta/final events need normalized extraction, bounded context/history, terminal-error and cancellation fixtures before implementation under the [onboarding gate](../spec/provider-onboarding.md). Runtime architecture/version and install provenance remain untested.

[Permissions](https://prod.cursor.com/docs/cli/reference/permissions) include reads, writes and shell execution with global/project configuration. SDK custom system prompts still load tool schemas, rules and skills. Neither print nor ask mode establishes isolation. Privacy mode, retention, hooks and telemetry require selected-route review; never point an investigation at the owner's workspace by default.

- **Next check:** inspect SDK package/auth/billing docs and CLI help without inference; determine whether a user can enforce included-only routing.
- **Reopen trigger:** documented subscription coverage, general-chat permission and effective tool/config isolation for the intended deployment.
- **Owner action:** none yet. Installation/login can establish local capability, not distribution rights; no paid fallback.
