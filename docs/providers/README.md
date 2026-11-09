# Provider capability index

Research checked 2026-11-08 against official documentation. The product uses player entitlements, not developer-funded inference or manual API-key setup. “Unverified” means no suitable public authorization was established, not that one cannot exist. Developer API references explain differences; they are not proposed billing fallbacks. Website links are not integrated conversations.

## Desktop adapters

These experimental adapters share the .NET session contract. Capability checks do not establish production or distribution eligibility.

| Provider | Documentation / adapter | Evidence |
| --- | --- | --- |
| Codex | [Guide](codex-cli.md) / [adapter](../../transports/dotnet/GameChat.Cli/CodexSession.cs) | Five live synthetic checks; owner reports Terraria chat worked |
| Antigravity | [Guide](antigravity-cli.md) / [adapter](../../transports/dotnet/GameChat.Cli/AntigravitySession.cs) | Offline protocol/process checks; owner test button ready |
| GitHub Copilot | [Guide](copilot-cli.md) / [adapter](../../transports/dotnet/GameChat.Cli/CopilotSession.cs) | Offline process checks; owner test button ready |
| Claude Code | [Guide](claude-code.md) / [adapter](../../transports/dotnet/GameChat.Cli/ChatSession.cs) | Offline checks; secondary UI option because the owner has no subscription |

## Other access research

See the [subscription comparison](../research/subscription-access.md), [free CLI options](../research/free-cli-options.md) and [OS models](../research/platform-assistants.md). [Poe](poe.md), [Puter](puter.md), [Perplexity](perplexity.md), [Mistral](mistral.md) and [consumer Copilot](copilot.md) have separate notes. Research candidates are not working adapters. Outreach remains deferred.

| Provider | Consumer account integration | Developer API | Website fallback |
| --- | --- | --- | --- |
| [ChatGPT](chatgpt.md) | Local open-source preview; paid distribution requires access | Available | Yes |
| [Claude](claude.md) | Third-party Claude.ai login prohibited by published policy | Available | Yes |
| [Gemini](gemini.md) | Unverified | Available | Yes |
| [Grok](grok.md) | Unverified | Available | Yes |
| [DeepSeek](deepseek.md) | Unverified | Available | Yes |
| [Muse](muse.md) | Identity pending | Unverified | Unverified |

All production integrations need provider-specific terms, privacy, platform support, credential handling, consent, and distribution review. Closing a stream locally must not be represented as confirmed provider-side cancellation or a guarantee of no charge without provider evidence.

The [historical companion adapters](../../companion/game_chat_companion/adapters/) are retained as earlier research. They are not the required backend or the current in-game implementation.
