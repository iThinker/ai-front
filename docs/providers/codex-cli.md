# Codex CLI: optional desktop research

Reviewed: 2026-11-10. **Verdict: Conditional local official-client experiment; distribution unverified.** Technical evidence: **live observed (scoped Mac/Windows ARM64)**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | User-owned ChatGPT login required by adapter; CLI status alone does not prove quota or credit source. API-key mode rejected. |
| Deployment/workload | Personal local observed; OSS/private-free/paid and downstream library distribution remain unqualified for this CLI route. Commercial/hosted app-server authentication restriction is scoped to that surface; do not infer all CLI hosting is forbidden. Prefer app-specific direct sign-in for new hosts. |
| Primary permission source | [Authentication](https://learn.chatgpt.com/docs/auth), [app-server policy](https://learn.chatgpt.com/docs/app-server#auth-endpoints); reviewed today, not a legal approval. |

## Integration and constraints

macOS and Windows ARM64 live observed; bounded JSONL turns, assistant extraction and process cancellation described below. Client-owned credentials; inherited hooks/tools and managed settings remain isolation risks. User/account data controls require route-specific review. For any new adapter use the [onboarding gate](../spec/provider-onboarding.md) and [shared normalization/plain fallback](../spec/content.md); runtime availability does not establish permission.

## Evidence and next check

- **Next check:** Review general-chat workload and downstream distribution permission before expanding the existing adapter.
- **Reopen trigger:** Official embedding guidance or written clarification for the target host and workload.
- **Owner action:** Existing installation/account suffices. Further inference cannot answer permission; no additional install recommended.

## Retained route details and evidence

Status: **experimental .NET adapter, not qualified for distribution or production**. A player installs and signs into the official CLI; chat and approved JSON context stay in the game workflow. This desktop mode does not establish support on mobile, web or consoles. See [official installation instructions](https://learn.chatgpt.com/docs/codex/cli).

## Interface and local checks

`CodexSession` uses [non-interactive JSONL](https://learn.chatgpt.com/docs/non-interactive-mode), sends bounded messages, approved context and completed history on stdin, and renders the completed agent message in the game. Each request uses a new ephemeral process; Stop kills it. The adapter does not select a model. It checks CLI capability and recognizes the CLI's ChatGPT login status before every request, rejects API-key and unknown modes, strips API-key environment variables and sets `forced_login_method=chatgpt`. The [configuration reference](https://learn.chatgpt.com/docs/config-file/config-reference) describes this login restriction. No credentials are copied or read by the SDK. Login status does not prove plan eligibility or exact funding.

The adapter ignores user configuration, starts in an empty temporary directory, requests a read-only sandbox, disables approvals, web search and selected tool, agent, plugin and hook features, and aborts on reported tool events. The CLI may run tools before reporting them; these controls do **not** establish complete effective isolation from managed policy, MCP, hooks, file reads or network activity. On 2026-11-08, Codex CLI 0.163.0 on macOS completed four authorized synthetic prompts using a reported ChatGPT login: exact text, JSON values, conversation history and refreshed consented context passed. Controller revoke and close state checks also passed. This limited test does not establish funding, tool isolation, cancellation during inference, other platforms or distribution approval.

## Windows evidence

On 2026-11-09, the native ARM64 CLI bundled with Codex desktop on Windows (0.167.0-alpha.3.2) reused the owner's ChatGPT login and answered one authorized AI-front context query. The test host supplied its package location through `AIFRONT_CODEX_PATH`; generic CLI discovery does not find the Windows Appx bundle automatically. Native process cancellation passed using an offline fixture. See [Windows validation](../testing/windows-vm.md#windows-validation-evidence).

## Distribution condition

The app-server [auth endpoints policy](https://learn.chatgpt.com/docs/app-server#auth-endpoints) states app-server authentication has never been permitted for commercial or hosted services; it recommends Sign in with ChatGPT. This restriction is about that authentication surface and does not establish a blanket ban on every local CLI invocation. Technical protocol availability does not grant commercial distribution rights. The [ChatGPT plan usage preview](https://developers.openai.com/siwc/token-sharing-open-source) describes open-source/local apps and directs paid or remotely hosted apps to an interest form; its [app-server guide](https://developers.openai.com/siwc/token-sharing-open-source/codex-app-server) uses app-owned OAuth, a distinct architecture, not borrowed CLI credentials.

Open questions for OpenAI: may a reusable SDK be distributed commercially across unrelated publishers and games using player-installed CLI sign-in? What approved account-mode check and tool-free execution controls apply? Are game chat and automatic consented state within the permitted use, and what plan, attribution and per-game registration conditions apply? Owner must obtain applicable approval.
