# ChatGPT / OpenAI

Reviewed: 2026-11-10. **Verdict: Conditional: eligible local personal/OSS app; paid/hosted approval required.** Technical evidence: **docs only; see linked route evidence**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | Direct browser account API: user ChatGPT plan, plus explicitly enabled user credits. Platform API is separate project billing (mismatch for this product). |
| Deployment/workload | Personal local need not be OSS. OSS and selected private apps are listed; private/free distribution is not automatically selected. Paid or remotely hosted access needs approval; downstream publishers assess each host independently. |
| Primary permission source | [Cookbook](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt); reviewed today, not a legal approval. |

## Integration and constraints

See [direct sign-in](chatgpt-sign-in.md) for protected account storage, runtime, chat and privacy qualification; [Codex](codex-cli.md) is a separate route. For any new adapter use the [onboarding gate](../spec/provider-onboarding.md) and [shared normalization/plain fallback](../spec/content.md); runtime availability does not establish permission.

## Evidence and next check

- **Next check:** Review one intended host against eligibility and user credit controls.
- **Reopen trigger:** Changed eligibility or host-specific access approval.
- **Owner action:** Existing account; no install needed. A focused direct-route inference test establishes runtime behavior, not distribution approval.

## Retained route details and evidence

Account-route eligibility rechecked 2026-11-09. See the separate [direct sign-in adapter guide](chatgpt-sign-in.md) for implementation and qualification; [Codex CLI](codex-cli.md) remains a separate route.

- **Consumer integration:** Sign in with ChatGPT supports PKCE and separate consent for eligible ChatGPT plan usage. OpenAI lists open-source projects, personal projects running locally and selected private apps; a local personal prototype need not be open source. It does not expose existing ChatGPT conversations. Paid or remotely hosted apps must request access; making the reusable library open source does not establish eligibility for every host application. [Overview](https://developers.openai.com/siwc/token-sharing-open-source), [integration guide](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt).
- **API alternative:** OpenAI Platform credentials and billing are a distinct path. Eligible Pro and Business subscribers can separately link an API organization to claim limited credits; do not assume every subscription includes them. [API credits](https://developers.openai.com/api/docs/guides/chatgpt-api-credits).
- **Protocol:** The plan flow lists account-specific models via `GET https://api.openai.com/v1/models`; use the selected account's returned slug. Use `POST /v1/responses` with `stream: true`, `store: false`, and wait for `response.completed`. HTTP requests send the required history each time; fields and tool capabilities are restricted. Do not assume normal API features apply to this flow. [Models and inference](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference), [preview limitations](https://developers.openai.com/siwc/token-sharing-open-source/preview-limitations).
- **Credentials/platforms:** The documented public-client flow requires a persisted host ID, browser authorization, PKCE, validation, and account-bound registration. It does not establish support for every Unity platform. Secure credential handling and distribution permission must be resolved for each target. [Overview](https://developers.openai.com/siwc/token-sharing-open-source).
- **Fallback:** Open [ChatGPT](https://chatgpt.com/) separately. Stream interruption is possible locally; provider-side cancellation and billing effects for this flow are unverified.
