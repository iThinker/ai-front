# Provider capability index

Research checked 2026-11-08 against official documentation. The product uses player entitlements, not developer-funded inference or manual API-key setup. “Unverified” means no suitable public authorization was established, not that one cannot exist. Developer API references explain differences; they are not proposed billing fallbacks. Website links are not integrated conversations.

Start with the [subscription comparison](../research/subscription-access.md) and [OS-model research](../research/platform-assistants.md). [Poe](poe.md) is a new strong subscription-login candidate; [Puter](puter.md) is an adjacent user-funded service using its own allowance. Additional notes cover [Perplexity](perplexity.md), [Mistral](mistral.md) and [Copilot](copilot.md). Research does not imply those adapters are implemented. [Outreach drafts](../outreach/README.md) request missing access and clarify commercial use.

| Provider | Consumer account integration | Developer API | Website fallback |
| --- | --- | --- | --- |
| [ChatGPT](chatgpt.md) | Local open-source preview; paid distribution requires access | Available | Yes |
| [Claude](claude.md) | Third-party Claude.ai login prohibited by published policy | Available | Yes |
| [Gemini](gemini.md) | Unverified | Available | Yes |
| [Grok](grok.md) | Unverified | Available | Yes |
| [DeepSeek](deepseek.md) | Unverified | Available | Yes |
| [Muse](muse.md) | Identity pending | Unverified | Unverified |

All production integrations need provider-specific terms, privacy, platform support, credential handling, consent, and distribution review. Closing a stream locally must not be represented as confirmed provider-side cancellation or a guarantee of no charge without provider evidence.

Adapter implementations: [ChatGPT](../../companion/game_chat_companion/adapters/chatgpt/), [Claude](../../companion/game_chat_companion/adapters/claude/), [Gemini](../../companion/game_chat_companion/adapters/gemini/), [Grok](../../companion/game_chat_companion/adapters/grok/), [DeepSeek](../../companion/game_chat_companion/adapters/deepseek/), and [Muse](../../companion/game_chat_companion/adapters/muse/). Only ChatGPT has integrated inference.
