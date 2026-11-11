# Qwen Code account and plan routes

Reviewed: 2026-11-10. Verdict: **conditional** subscription-backed local coding client; **unverified** general AI-front entitlement. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Verdict |
| --- | --- | --- |
| Qwen Account OAuth | Active Qwen Plus/Pro user subscription | Conditional; genuinely no manual key, workload/distribution unresolved |
| QwenCloud / Model Studio plans | Plan-specific user/team quota | Separate entitlement with scope restrictions; manual key mismatches onboarding |
| Standard/third-party API | API account pays | Separate billed route; not consumer membership inclusion |

[Current official authentication](https://github.com/QwenLM/qwen-code/blob/main/docs/users/configuration/auth.md) requires Plus/Pro for subscription OAuth and tells unattended environments to use API-key methods. The official [policy adjustment](https://github.com/QwenLM/qwen-code/issues/3203) states that free OAuth ended **2026-04-15**. Earlier 1,000/day claims are historical and must not drive free-enrollment recommendations.

## Integration and constraints

Browser login authorizes Qwen Code; it is not permission to clone its OAuth client or import credentials into AI-front. Storage, refresh/revocation, workspace/account separation and cached-login headless support remain to inspect. [Headless](https://qwenlm.github.io/qwen-code-docs/en/users/features/headless/) documents JSON streaming/resume; the [TypeScript SDK](https://qwenlm.github.io/qwen-code-docs/en/developers/sdk-typescript/) documents partial messages and tool exclusions. Bound history/context and verify assistant extraction, terminal errors and cancellation through the [onboarding gate](../spec/provider-onboarding.md); preserve plain fallback and intentional JSON.

The [official repository](https://github.com/QwenLM/qwen-code) supplies client/runtime/license evidence; exact version and macOS/Linux/Windows architecture behavior remain untested. Client source licensing does not license subscription service use. Safe mode retains tools; a zero-call limit does not prove schemas or startup hooks are removed. Configuration, MCP, rules, telemetry and account privacy need selected-version isolation evidence.

[Model Studio personal Token Plan](https://www.alibabacloud.com/help/en/model-studio/token-plan-personal-overview.md) is a separate coding/agent workload, not proof of general Qwen OAuth terms. Public documentation checked here does not settle general personal-local chat, OSS/private/free integration, paid apps, remote hosting or unrelated downstream SDK publishers. Quota and charge/fallback enforcement must be established for the selected account, not inferred from compatibility.

- **Next check:** resolve subscription permitted workload and approved third-party client boundary before any install/account test.
- **Reopen trigger:** explicit general-host permission and verified cached-account/tool/billing isolation.
- **Owner action:** existing eligible Plus/Pro account only after scope approval; paid plan required if none. Do not purchase to investigate.
