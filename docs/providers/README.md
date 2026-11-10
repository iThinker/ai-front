# Provider capability index

Access research checked 2026-11-08 against official documentation. AI-front uses user-owned entitlements, not developer-funded inference or manual API-key setup. “Unverified” means no suitable public authorization was established, not that one cannot exist. Developer API references explain differences; they are not proposed billing fallbacks. Website links are not integrated conversations.

New integrations follow the [onboarding gate](../spec/provider-onboarding.md), [response contract](../spec/content.md) and [provider guide template](TEMPLATE.md). Shared normalization and readable fallback apply to every adapter; wire extraction and account/platform qualification remain provider-specific. [Progress](../PROGRESS.md) records current implementation evidence.

## Desktop adapters

These experimental adapters share the .NET session contract. Capability checks do not establish production or distribution eligibility.

| Provider | Documentation / adapter | Evidence |
| --- | --- | --- |
| ChatGPT sign-in | [Guide](chatgpt-sign-in.md) / [adapter](../../src/AIFront.Providers.ChatGpt/) | Direct browser account route; no CLI installation. See guide for current fixture/native/live evidence and distribution limits |
| Codex | [Guide](codex-cli.md) / [adapter](../../transports/dotnet/GameChat.Cli/CodexSession.cs) | Mac and Windows context checks using the owner's login; wider qualification remains open |
| Antigravity | [Guide](antigravity-cli.md) / [adapter](../../transports/dotnet/GameChat.Cli/AntigravitySession.cs) | One Windows context check passed; release blocked by published third-party access restrictions |
| GitHub Copilot | [Guide](copilot-cli.md) / [adapter](../../transports/dotnet/GameChat.Cli/CopilotSession.cs) | One Windows context check passed; account-mode, tool and distribution qualification remain open |
| Claude Code | [Guide](claude-code.md) / [adapter](../../transports/dotnet/GameChat.Cli/ChatSession.cs) | Offline checks; no live-account qualification |

## Other access research

The [OpenClaw analysis](../research/openclaw-access.md) distinguishes subscription, API and local-model funding. [New frontend options](../research/new-frontend-options.md) covers host model APIs, Junie, Cursor, Amp, Continue and ACP; these are research leads, not new supported adapters.

See the [subscription comparison](../research/subscription-access.md), [free CLI options](../research/free-cli-options.md) and [OS models](../research/platform-assistants.md). [Poe](poe.md), [Puter](puter.md), [Perplexity](perplexity.md), [Mistral](mistral.md) and [consumer Copilot](copilot.md) have separate notes. Research candidates are not working adapters. Outreach remains deferred.

| Provider | Consumer account integration | Developer API | Website fallback |
| --- | --- | --- | --- |
| [ChatGPT](chatgpt.md) | Open-source or local personal-project preview; paid/hosted distribution requires access | Available, with separate billing unless using the approved plan-usage flow | Yes |
| [Claude](claude.md) | Third-party Claude.ai login prohibited by published policy | Available | Yes |
| [Gemini](gemini.md) | Unverified | Available | Yes |
| [Grok](grok.md) | Unverified | Available | Yes |
| [DeepSeek](deepseek.md) | Unverified | Available | Yes |
| [Muse](muse.md) | Identity pending | Unverified | Unverified |

All production integrations need provider-specific terms, privacy, platform support, credential handling, consent, and distribution review. Closing a stream locally must not be represented as confirmed provider-side cancellation or a guarantee of no charge without provider evidence.

The [historical companion adapters](../../companion/game_chat_companion/adapters/) are retained as earlier research. They are not the required backend or the current in-game implementation.
