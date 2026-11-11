# Amp CLI and linked subscriptions

Reviewed: 2026-11-10. Verdict: **conditional** local intermediary; **unverified** reusable general AI-front. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Verdict |
| --- | --- | --- |
| Amp linked ChatGPT subscription | User's linked subscription for eligible models | Conditional; other model/support requests and fallback need enforcement |
| Amp-hosted model usage | Amp user/workspace credits | Separate intermediary entitlement, not original provider-plan inclusion |
| API key / workspace gateway | Key owner or organization | Manual/shared billing route mismatches the intended default |

[Pricing](https://ampcode.com/docs/pricing) now describes a free Hobby tier supporting subscriptions, own runners and keys; it does not establish unlimited free hosted inference. Do not carry forward old ad-supported-free claims. [Model routing](https://ampcode.com/docs/customize/model-routing) defaults to Amp credits, supports personal/workspace connections and documents remaining-provider routing (explicitly for unmatched Bedrock mappings). The selected subscription’s exact failure behavior remains unverified. Enterprise fees can apply. **Inference:** a linked ChatGPT account alone cannot establish no-fallback billing.

## Integration and constraints

[CLI](https://ampcode.com/docs/cli) supports macOS/Linux and Windows through WSL, not demonstrated native Windows. Browser `amp login`, saved account listing/switch/logout are documented; running processes retain their initial account and an environment API key overrides saved accounts. Do not extract linked-provider tokens. Storage protection, refresh/revocation and exact version remain uninspected.

[Execute mode](https://ampcode.com/docs/cli/execute-mode) and streaming JSON are promising for a frontend, but assistant-only extraction, terminal-error handling, bounded context/history, cancellation and retry require [onboarding](../spec/provider-onboarding.md) fixtures. Modes/presets select models; supporting requests must be included when auditing routing. Tools, plugins, MCP and global/project instructions require effective startup isolation; declining tool callbacks alone is insufficient.

[License terms](https://ampcode.com/terms) grant nontransferable, nonsublicensable access, incorporate the [AUP](https://ampcode.com/terms/aup), and describe retained user content and third-party processing. Enterprise retention treatment is model/feature dependent; no general no-retention claim applies. Official subscription support is technical evidence, not a transferable permission grant for every upstream service or embedding host. Personal local evaluation is distinct from OSS, private/free, paid, remotely hosted and downstream-library use, all unqualified here.

- **Next check:** inspect routing schema and all per-turn model paths to find an enforceable subscription-only failure mode before login/inference.
- **Reopen trigger:** fail-closed routing, effective tool isolation and permission for the chosen noncoding/downstream deployment.
- **Owner action:** no installation recommended until routing gate clears; an Amp account is additional to ChatGPT. No credits, hosted orb or paid fallback.
