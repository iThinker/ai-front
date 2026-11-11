# Gemini CLI: optional desktop CLI research

Reviewed: 2026-11-10. **Verdict: Mismatch for individual subscription route; direct backend OAuth blocked.** Technical evidence: **docs only; see linked route evidence**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | Official June 18 announcement ends individual free/Google AI Pro/Ultra serving; enterprise/API modes are separate entitlements and possible user/org project billing. Older individual auth pages conflict. |
| Deployment/workload | Apache-2.0 client license is separate from service terms. Direct third-party backend access with CLI OAuth is prohibited. Official binary hosting scope for personal-local/OSS/private-free/paid/remote/downstream remains unverified; individual entitlement removal independently prevents this candidate. |
| Primary permission source | [Official transition](https://github.com/google-gemini/gemini-cli/discussions/28017), [route-specific terms](https://geminicli.com/docs/resources/tos-privacy/); reviewed today, not a legal approval. |

## Integration and constraints

Docs only; no install/login/inference. Node desktop CLI, streaming/ACP, model routing, session/hook/privacy and policy caveats retained below. Do not substitute Antigravity terms for Gemini CLI’s service-specific terms. For any new adapter use the [onboarding gate](../spec/provider-onboarding.md) and [shared normalization/plain fallback](../spec/content.md); runtime availability does not establish permission.

## Evidence and next check

- **Next check:** Reconcile transition announcement with older authentication/quota documentation before any individual-account recommendation.
- **Reopen trigger:** Restored supported individual route plus clarified embedding permission.
- **Owner action:** None; installation cannot restore removed entitlement. Enterprise testing requires a distinct owner-approved scope.

## Retained route details and evidence

**Not a current individual-account candidate.** Google's [June 18, 2026 announcement](https://github.com/google-gemini/gemini-cli/discussions/28017) says Gemini CLI stopped serving free and Google AI Pro/Ultra individual accounts; those users moved to Antigravity CLI. See [free CLI options](../research/free-cli-options.md). Enterprise and API-key modes do not establish the desired player entitlement. Google prohibits third-party software from directly accessing Gemini CLI's backend using its OAuth credentials. Never extract or copy OAuth credentials; the [CLI license and service terms are separate](https://geminicli.com/docs/resources/tos-privacy/).

- **Experience:** Player installs the official CLI and signs in with their own Google account; the game launches it and renders chat. Gemini's desktop/web app is a different interface and does not establish that the CLI is installed. This is the user-requested optional desktop path, not a required SDK dependency. Marketplace executable-dependency review still applies.
- **Entitlement:** Older [authentication](https://geminicli.com/docs/get-started/authentication/) and quota pages may still describe individual plans, but the later transition announcement supersedes them. Do not fall back to API keys or Vertex billing.
- **Transport:** [Headless](https://geminicli.com/docs/cli/headless/) accepts stdin/prompt and provides JSON or newline-delimited `stream-json`; [`--resume`](https://geminicli.com/docs/cli/cli-reference/) restores sessions. Pass explicitly consented bounded JSON as prompt input. [ACP mode](https://geminicli.com/docs/cli/acp-mode/) is experimental and documents prompt cancellation; its embedding and account terms require confirmation. No separate SDK entitlement is established. Process termination, session clearing and consent revocation need testing.
- **Safety and privacy:** Tools, extensions, MCP servers, hooks, project instructions and settings can access local resources or affect output. [Policy deny rules](https://geminicli.com/docs/core/policy-engine/) and tool allowlists need verification alongside extension and MCP suppression; sandboxing is not enabled by default. Avoid inherited unsafe configuration. Chat and context go to Google, may persist locally, and follow the account's [privacy terms](https://geminicli.com/docs/resources/tos-privacy/). Disclose game transcript access.
- **Platforms:** [Documented requirements](https://geminicli.com/docs/get-started/installation/) include macOS, Windows or Ubuntu, Node.js and internet. No mobile/web/console support is established. No installation, login or inference was performed.
