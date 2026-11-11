# Z.ai / GLM Coding Plan / ZCode

Reviewed: 2026-11-10. Verdict: **blocked** for unapproved AI-front SDK integration; **conditional** for specifically supported clients. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Verdict |
| --- | --- | --- |
| ZCode account authorization | User GLM Coding Plan quota | Approved own-client coding route; not third-party OAuth permission |
| Officially supported tools | User plan through configured key | Conditional tool-specific scope; manual entry mismatches AI-front |
| Arbitrary SDK/custom frontend | User plan is technically reachable | Blocked without separate written agreement |
| General API | Prepaid/resource-package customer | Separate entitlement; manual-key mismatch |

[Subscription terms, Usage Scenario Restrictions](https://docs.z.ai/legal-agreement/subscription-terms) restrict unsupported SDK/integrations, own-app general API access and free or paid repackaging/proxying absent written agreement. This covers personal custom SDK, OSS/private/free, paid, remotely hosted and downstream integrations unless specifically authorized; a library approval must not be assumed transferable.

Avoid overstating a universal coding-only ban: [current Usage Policy](https://docs.z.ai/devpack/usage-policy) mentions everyday office work, and the [supported-tool list](https://docs.z.ai/devpack/tool/others) includes OpenClaw, Hermes and **SillyTavern roleplay**, with best-effort service. In contrast, [ZCode connection instructions](https://zcode.z.ai/en/docs/configuration) still label Coding endpoints coding-only. Preserve this source tension and qualify the exact client/workload. It does not approve AI-front.

## Integration and constraints

ZCode browser authorization binds an account and routes its quota automatically; generated keys are a separate mode. No app-specific public third-party OAuth registration was established. Credential storage, refresh/revocation, account switching, architecture support and runtime license remain uninspected.

Plans now use credits and weekly limits; general API endpoints are separate. Do not route exhausted plans into prepaid resources. Subscription auto-renewal and user/organization payer require review; a BigModel trial documented for new accounts is five days, not standing free access or universal global eligibility.

ZCode tools, hooks, browser, MCP, memory and remote features need explicit isolation and privacy/telemetry evidence. No bounded general-chat transport, assistant extraction, terminal/cancel or shared response normalization has been tested. Compatible OpenAI/Anthropic endpoints do not settle these requirements.

- **Next check:** compare current supported-tool and agreement scope; seek explicit AI-front approval only when owner authorizes outreach.
- **Reopen trigger:** AI-front listed as supported or written permission covering host/deployment/workload and no manual-key flow.
- **Owner action:** none. Installing or buying a plan cannot remove the published SDK restriction.
