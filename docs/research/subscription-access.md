# Personal account access research

> Dated investigation: use the [current provider dossiers](../providers/README.md), [research framework](provider-framework.md) and [owner shortlist](../testing/provider-owner-checks.md) for current decisions. Earlier game-specific scope and rankings below are historical evidence, not the active delivery plan.

Historical research below uses the earlier game-focused scope. The current [product brief](../PRODUCT.md) governs AI-front's general host scope and automatic context. For the latest additional findings, see [OpenClaw access](openclaw-access.md) and [new frontend options](new-frontend-options.md); the older entries below have not all been requalified.

Checked 2026-11-08. Goal: in-game chat using a player's account or subscription, optional consented game context, no developer inference bill or own backend, and no mandatory companion executable. Findings are documentary, not live-account or distribution approval.

| Candidate | Personal inference entitlement | In-game path and remaining gate |
| --- | --- | --- |
| [Poe](../providers/poe.md) | Existing Poe subscription points; OAuth creates a user-owned API key | Direct text API and app-owned UI appear plausible; OAuth issues the user credential automatically. Confirm commercial terms and Unity auth. |
| [Hugging Face](../providers/huggingface.md) | PRO includes $2/month general compute credits; free users must purchase credits | Public OAuth inference scope and direct HTTP; conditional on router token billing, commercial multi-game terms, and platform verification. |
| [Puter](../providers/puter.md) | Puter allowance and user-funded usage, not underlying provider subscriptions | JavaScript text SDK; browser origin, native Unity integration, and commercial terms unverified. Third-party cloud. |
| [Perplexity](../providers/perplexity.md) | Consumer subscription and developer API are separate | No documented subscription-backed delegated inference found. |
| [Mistral](../providers/mistral.md) | API credits separate from subscriptions | No documented subscription-backed delegated inference found. |
| [Consumer Copilot](../providers/copilot.md) | Consumer chat; work Copilot APIs have distinct requirements | No documented consumer delegated inference found. |
| [ChatGPT](../providers/chatgpt.md), [Claude](../providers/claude.md), [Gemini](../providers/gemini.md), [Grok](../providers/grok.md), [DeepSeek](../providers/deepseek.md) | See existing provider research | Existing prototypes and website/desktop flows do not themselves establish this full target. |
| [Muse](../providers/muse.md) | Unknown | Identify the product before researching its entitlement. |

None of the candidates above is confirmed for commercial Unity distribution under every stated constraint. Player consent for inference does not automatically authorize disclosure of game context.

See [delegated access](delegated-access.md) for public client IDs, independent game registrations and non-AI comparisons.
