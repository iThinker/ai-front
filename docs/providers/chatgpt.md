# ChatGPT / OpenAI

Reviewed: 2026-11-10. **Verdict: Conditional: eligible local personal/OSS app; paid/hosted approval required.** Technical evidence: **docs only; see linked route evidence**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | Direct browser account API: user ChatGPT plan, plus explicitly enabled user credits. Platform API is separate project billing (mismatch for this product). |
| Deployment/workload | Personal local need not be OSS. OSS and selected private apps are listed; private/free distribution is not automatically selected. Paid or remotely hosted access needs approval; downstream publishers assess each host independently. |
| Primary permission source | [Cookbook](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt); reviewed today, not a legal approval. |

## Integration and constraints

See [direct sign-in](chatgpt-sign-in.md) for app-specific PKCE/plan consent, protected account storage, per-account model discovery, terminal Responses streaming and privacy qualification. It does not expose existing ChatGPT conversations. macOS/Windows account reuse is observed; direct inference remains separate from CLI evidence. Linux/browser/mobile are unqualified. [Codex](codex-cli.md) is a separate official-client route with its own authentication and execution risks.

The [2026-11-22 DevKit assessment](chatgpt-sign-in.md#official-devkit-comparison--2026-11-22) confirms that the official SDK uses our existing direct route. Its noncommercial code license does not confer commercial development/testing or service rights. Independently authored native macOS Unity/Godot adapters now implement direct sign-in; their offline/native evidence is separate from live entitlement and other-platform qualification.

The [Platform API credit program](https://developers.openai.com/api/docs/guides/chatgpt-api-credits) can require separately linking an eligible subscriber’s API organization; it is not blanket subscription entitlement. Model/tool feature limits are route-specific; see [plan-use limitations](https://developers.openai.com/siwc/token-sharing-open-source/preview-limitations). Local cancellation does not establish server cancellation or billing reversal.

## Evidence and next check

- **Next check:** Review one intended host against eligibility and user credit controls.
- **Reopen trigger:** Changed eligibility or host-specific access approval.
- **Owner action:** Use an eligible account; no additional installation needed for the direct route. A focused direct-route inference test establishes runtime behavior, not distribution approval.
