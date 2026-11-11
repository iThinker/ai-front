# Optional player-installed CLI access

Historical game-SDK research, retained for context. Use the current [provider catalog](../providers/README.md) and [research framework](provider-framework.md) for route verdicts and evaluation; approved-JSON language below is not the current AI-front flow.

This user-requested desktop mode would use a player's installed official client while displaying chat and attaching approved JSON context inside the game. It is an optional transport for the reusable multi-engine SDK, not a mandatory helper or a developer-funded service.

| Client | Useful interface | Main unresolved condition |
| --- | --- | --- |
| [Claude Code](../providers/claude-code.md) | Structured streaming/sessions; explicit permission to host the unmodified binary under conditions | General game-chat and multi-publisher use, authentication requirements and tool/config isolation |
| [Copilot CLI/SDK](../providers/copilot-cli.md) | Official SDK can use an installed CLI, user login, streaming and sessions | Commercial game rights, subscription/overage identity and tool policy |
| [Codex](../providers/codex-cli.md) | JSONL execution and app-server conversation/interrupt protocol | App-server authentication has a commercial restriction; CLI invocation does not automatically bypass it |
| [Antigravity and other free options](free-cli-options.md) | Personal-account CLI candidates with headless interfaces | Account funding, tool isolation and permission for game-hosted SDK use remain unresolved |
| [Gemini CLI](../providers/gemini-cli.md) | Structured headless output, resume and experimental ACP | Individual free/Google AI plans moved to Antigravity in June 2026 |
| [Qwen Code and others](other-cli-options.md) | Some personal-login/headless interfaces exist | Coding-client entitlement is not automatically general game-chat permission |

## Player flow

1. Choose an optional desktop client and follow its official installation/sign-in instructions.
2. Verify its actual executable/version and permitted player-owned funding mode. A desktop app does not necessarily install a CLI.
3. Start an SDK-owned session through a documented structured protocol. Do not read or copy credential files.
4. Send the message and approved JSON context as stdin/protocol data; render text in-game. Stop cancels only that session/process.

## Before enabling a transport

- Use argument-safe process launch, a neutral working directory and bounded messages/output/queues/deadlines. Never put context or credentials in command-line arguments or logs.
- Track only this SDK/game's sessions; never resume an arbitrary latest user conversation.
- Verify authentication precedence and funding. Unknown identity, developer credentials or unexpected API/provider fallback must fail closed.
- Prove tool isolation for the exact version: no unapproved shell/files/browser/MCP, hooks, skills or extensions. Read-only sandboxing and a “do not use tools” prompt are insufficient.
- Verify cancellation, terminal events, local transcript retention, telemetry and clear/disconnect behavior. The game process still receives text for its UI.
- Confirm provider permission for general chat and downstream SDK publishers. This desktop process design does not establish mobile/Web/console support or marketplace acceptance of executable dependencies.

Published restrictions and unresolved interpretation are different. Where a provider already permits hosting its client, do not invent a separate approval requirement; verify compliance with those conditions. Ask targeted questions where the terms do not settle the SDK's use. The explicit Codex authentication restriction remains relevant.

Experimental [.NET](../../transports/dotnet/README.md) and [Java](../../transports/java/README.md) implementations now support offline tests and explicitly opted-in Claude Code requests. Version/help checks against an official local binary confirmed advertised controls, not effective account or managed-policy behavior. Codex has a compatibility diagnostic, not an enabled transport. No live CLI inference was performed. Current qualification and follow-up questions are recorded in the [provider catalog](../providers/README.md) under the [research framework](provider-framework.md). Outreach remains deferred; these historical transport claims do not describe current implementation evidence.
