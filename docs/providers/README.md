# Provider and access-route catalog

Reviewed 2026-11-10; ChatGPT direct route updated 2026-11-22. This catalog is research, not a list of approved integrations. Read the [research framework](../research/provider-framework.md) first: permission, funding and technical evidence are separate. **Conditional** names requirements; **blocked** names a published conflict; **mismatch** means the route supplies a different entitlement or billing model; **unverified** means sufficient public evidence was not established. None means “all uses of this provider are impossible.”

Each linked dossier covers the applicable workload/deployment, authentication, runtime, chat behavior, privacy, quota, unknowns and the change that would reopen the decision. New records use the [template](TEMPLATE.md). The [account evaluation shortlist](../testing/provider-owner-checks.md) prioritizes meaningful next steps; do not install every product in this catalog.

## Personal-account and official-client routes

| Product / route | Funding and scoped assessment | Evidence |
| --- | --- | --- |
| [ChatGPT](chatgpt.md) / [direct sign-in](chatgpt-sign-in.md) | User plan; conditional local personal/OSS access. Paid/hosted and downstream deployments need separate eligibility; DevKit source has a separate noncommercial license | Independent reference/native macOS adapters use the same documented route; offline/native checks. Direct live inference remains unqualified; CLI connections stay available |
| [Codex official client](codex-cli.md) | User ChatGPT entitlement; local client experiment, general distributed-host permission remains unverified | Scoped Mac/Windows live replies |
| [GitHub Copilot CLI/SDK](copilot-cli.md) | User GitHub Copilot entitlement; conditional. SDK, auth mode, tool isolation and distribution need separate checks | CLI Windows live reply; SDK still separate research |
| [Claude Code](claude-code.md) | User Claude plan through conditionally permitted unmodified-client hosting; preserve required auth options and assess applicable terms | Offline adapter evidence; eligible-plan live qualification remains open |
| [Junie CLI/Lite/ACP](junie.md) | Free no-card Lite or user JetBrains plan; conditional editor/local route. General-host rights and noninteractive isolation unresolved | Verified Mac ARM64 install/help; no account/inference |
| [Cursor CLI/SDK](cursor.md) | Official SDK user keys use the user's plan and shared pools; candidate local route. Prepaid/overage, child model charges and deployment gates remain | Docs only |
| [Mistral Vibe Code](mistral.md) | Browser login, included plan budget and editor ACP; conditional coding-client route. Free-mode/overage, general-host scope and isolation unresolved | Docs only |
| [Meta Muse Code](muse.md) | CLI subscription and preview SDK; general-host permission, key precedence and Contributor training mode need qualification | Docs only |
| [Qwen Code](qwen-code.md) | Plus/Pro browser subscription route; prior free OAuth allowance ended. General-chat use unverified | Docs only |
| [Amp](amp.md) | Intermediary can link personal subscriptions; funding/routing isolation and downstream scope unresolved | Docs only |
| [Continue](continue.md) | Configured providers/keys/credits; an existing consumer-plan route is unverified | Docs only |
| [VS Code Language Model API](vscode-language-models.md) | Conditional inside VS Code with host/provider consent and quota; not an established standalone-app relay | Docs only |

## Restricted, mismatched or unverified routes

These remain useful research records. Follow their reopen triggers rather than deleting them or attempting credential workarounds.

| Product / assessed route | Current limitation |
| --- | --- |
| [Antigravity third-party frontend](antigravity-cli.md) | Published third-party-access restriction blocks assessed release; a prior Windows reply is still valid technical evidence |
| [Claude.ai direct OAuth](claude.md) | Third-party Claude.ai OAuth restriction; official-client hosting is a different, conditional route |
| [Gemini CLI individual access](gemini-cli.md) | Documented individual entitlement changes and third-party backend restrictions; enterprise access is a separate scope |
| [Gemini consumer account](gemini.md) | No sufficient public delegated consumer-plan route established; developer API has separate billing/age/region conditions |
| [Microsoft consumer Copilot](copilot.md) | Consumer subscription route unverified; not the GitHub Copilot product |
| [Grok direct consumer access](grok.md) | Consumer subscription and xAI API billing are distinct; direct delegated plan route unverified |
| [DeepSeek consumer chat](deepseek.md) | Public metered API does not establish consumer-session delegation |
| [Perplexity consumer plans](perplexity.md) | Consumer membership and API allowance/billing require separate assessment |
| [Mistral Vibe Work/Chat](mistral.md) | Direct third-party consumer frontend remains unverified; Vibe Code is a separate conditional route |
| [Meta AI consumer assistant](meta-ai.md) | Connectors into Meta AI are the reverse direction; Model API is separate from consumer entitlement |
| [Kimi / Kimi Code](kimi.md) | Commercial repackaging restriction, coding-plan scope and manual-key route; general-host use not qualified |
| [Z.ai / ZCode](zai.md) | Approved tools can include noncoding uses; unapproved SDK integrations/redistribution are explicitly restricted |
| [MiniMax](minimax.md) | Subscription keys, shared-credit migration and fallback create onboarding/funding gates |
| [Windsurf / Devin Desktop](windsurf.md) | Internal-use/service terms and no established generic user-plan frontend route |
| [Replit](replit.md) | Managed app inference charges the app owner, not automatically each downstream user's personal entitlement |

## Aggregators and user-credit services

These may preserve user funding, but introduce their own account/points/credits. They do not automatically reuse a ChatGPT, Claude or other upstream subscription.

| Service | Route and remaining condition |
| --- | --- |
| [Poe](poe.md) | Public PKCE for external clients, internally issued user credential and Poe points; paid models need subscription/add-on points. Browser authorization observed; no live reply independently verified. Older API terms and commercial/downstream scope require reconciliation |
| [OpenRouter](openrouter.md) | User-authorized PKCE and OpenRouter credits; verify workspace payer, limits and redistribution scope |
| [Hugging Face](huggingface.md) | OAuth plus limited user compute credits; router-scope compatibility, overage and deployment remain conditional |
| [Puter](puter.md) | User-pays SDK/cloud service; separate wallet, origins, native embedding and platform/terms qualification |

## Local hardware alternatives

These remove hosted inference charges by using the user's hardware. They are alternatives, not subscription piggybacking; model/runtime licenses and hardware support still apply.

| Route | Assessment |
| --- | --- |
| [Ollama](ollama.md) | Local runtime/API; resource, endpoint, model-license and redistribution qualification |
| [LM Studio](lm-studio.md) | Local desktop/server route; distribution terms, authentication and installed model capabilities |
| [Apple Foundation Models](apple-foundation-models.md) | Conditional on eligible device/OS and framework availability; no consumer-chat login |
| [Windows built-in AI / Foundry Local](windows-local-ai.md) | Distinct hardware/runtime routes; VM testing of cloud clients does not qualify local NPU/GPU inference |

## Using the evidence

[OpenClaw](../research/openclaw-access.md) illustrates why open-source software can still use paid APIs, subscription allowances, local compute or unsupported credential routes. [Research reports](../research/README.md) preserve earlier investigations and protocol/architecture comparisons. [Implementation onboarding](../spec/provider-onboarding.md) and [content normalization](../spec/content.md) apply after a route justifies an adapter. Existing adapters and a successful response do not grant permission to distribute a new product.
