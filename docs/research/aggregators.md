# Aggregator follow-up

> Dated investigation: use the [current provider dossiers](../providers/README.md), [research framework](provider-framework.md) and [owner shortlist](../testing/provider-owner-checks.md) for current decisions. Earlier game-specific scope and rankings below are historical evidence, not the active delivery plan.

2026-11-08. Aggregators are separate from the preferred direct provider and optional official CLI paths. None qualifies as a released integration without native callback, commercial multi-publisher SDK, privacy and player-billing confirmation. No live account, paid request or registration was performed.

| Service | Documented player entitlement and remaining questions |
| --- | --- |
| OpenRouter | The [PKCE guide](https://openrouter.ai/docs/guides/overview/auth/oauth) describes sending the player to `/auth` with a callback and S256 challenge, then exchanging the returned code and verifier for a user-controlled key; its example exchange has no bearer header. Loopback callbacks on arbitrary ports and `state` are documented. Requests use the authorizing account's OpenRouter credits; the flow can select a workspace, so verify it is the player's own funded account, not a developer workspace. The separate [authorization-code API](https://openrouter.ai/docs/api/api-reference/o-auth/create-auth-keys-code) documents bearer authentication and optional key credit limit; it does not establish a spend limit for the browser flow. Confirm player-controlled limits, revocation, native callback handling, commercial multi-publisher SDK terms and billing before use. This is an OpenRouter account and credit balance, not another provider's subscription. [Support](https://openrouter.ai/support) describes a small test allowance and paid top-ups; no automatic paid fallback. |
| Poe | Existing Poe points and public OAuth are promising; commercial reuse and native platform callbacks remain open. See [Poe](../providers/poe.md). |
| Hugging Face | Limited account compute credits and OAuth are conditional on router billing, overage, commercial terms and native use. See [Hugging Face](../providers/huggingface.md). |
| Puter | Separate user-funded service and JavaScript integration; native embedding, origins and terms remain unverified. See [Puter](../providers/puter.md). |

An internally issued user credential is distinct from manually asking for an API key; neither PKCE nor a credit limit alone establishes that distributed games may use the service or who ultimately pays. Preserve no vendor/developer inference liability and do not enable an integration before the outstanding conditions are resolved.
