# Provider capability index

Research checked 2026-11-08 against official documentation. “Unverified” means no suitable public authorization was established, not that one cannot exist. API options require a separately designed credential and billing flow; they are not implemented by this index. Website links open a separate service, not an integrated conversation.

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
