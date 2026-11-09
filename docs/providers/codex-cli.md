# Codex CLI: optional desktop research

Status: **research only; not qualified for distribution or enabled in the SDK**. This optional mode would let a player install and configure the official Codex CLI while the game displays the conversation and supplies explicitly consented JSON state. It is separate from the SDK's no-required-helper baseline and does not establish support on mobile, web or consoles. [Official install and platform instructions](https://learn.chatgpt.com/docs/codex/cli) cover macOS, Linux and Windows; platform and packaging behavior still require qualification.

## Interface capabilities

[Codex app-server](https://learn.chatgpt.com/docs/app-server) is a documented local client protocol: launch `codex app-server --listen stdio://`, send newline-delimited JSON-RPC `initialize`/`initialized`, create or resume a thread, start a turn with chat and approved state, render `item/agentMessage/delta`, and use `turn/interrupt` for Stop. Check `turn/completed` status; preserve the thread ID for `thread/resume`. Model selection should use supported defaults or `model/list`, never a bundled model name; a catalog alone does not prove entitlement.

For comparison, [non-interactive mode](https://learn.chatgpt.com/docs/non-interactive-mode) documents `codex exec --json` JSONL events and `codex exec resume <SESSION_ID>`. These are illustrative commands, not executed tests. JSONL includes agent/tool events; incremental text streaming and cancellation semantics need verification for this mode. App-server is the more appropriate candidate for an embedded interactive UI.

The local binary reported `codex-cli 0.163.0`; read-only version and help inspection confirmed `--json`, `resume`, `--ephemeral`, `--ignore-user-config`, and sandbox choices. No login, inference or account inspection was performed. CLI versions and available features may differ.

## Security and funding gates

[Authentication](https://learn.chatgpt.com/docs/auth) supports both ChatGPT subscription and usage-billed API keys. An eventual adapter must positively establish the permitted player plan mode before each request and fail closed on unknown, changed, API-key or other modes, with no API-billing fallback. Do not extract or copy CLI credentials. Whether a permitted integration can reliably establish that mode without prohibited authentication endpoints is unresolved.

Read-only sandboxing is **not tool disablement**: Codex can still execute commands and read files. No supported complete tool-disable guarantee was established. Before implementation, establish enforceable isolation, no unapproved filesystem/network access, and protection against inherited project/user configuration, MCP servers, instructions and hooks. `--ignore-user-config` alone is not proof of isolation. Confirm retention and deletion of local threads and transcripts, context boundaries, revocation and cancellation behavior.

## Distribution condition

The app-server [auth endpoints policy](https://learn.chatgpt.com/docs/app-server#auth-endpoints) states app-server authentication has never been permitted for commercial or hosted services; it recommends Sign in with ChatGPT. This restriction is about that authentication surface and does not establish a blanket ban on every local CLI invocation. Technical protocol availability does not grant commercial distribution rights. The [ChatGPT plan usage preview](https://developers.openai.com/siwc/token-sharing-open-source) describes open-source/local apps and directs paid or remotely hosted apps to an interest form; its [app-server guide](https://developers.openai.com/siwc/token-sharing-open-source/codex-app-server) uses app-owned OAuth, a distinct architecture, not borrowed CLI credentials.

Open questions for OpenAI: may a reusable SDK be distributed commercially across unrelated publishers and games using player-installed CLI sign-in? What approved account-mode check and tool-free execution controls apply? Are game chat and automatic consented state within the permitted use, and what plan, attribution and per-game registration conditions apply? Owner must obtain applicable approval and perform any live account test.
