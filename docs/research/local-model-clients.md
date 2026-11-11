# Player-installed local model clients

> Dated investigation: use the [current provider dossiers](../providers/README.md), [research framework](provider-framework.md) and [owner shortlist](../testing/provider-owner-checks.md) for current decisions. Earlier game-specific scope and rankings below are historical evidence, not the active delivery plan.

2026-11-08. The requested official CLI option retains priority. [Ollama](../providers/ollama.md) and [LM Studio](../providers/lm-studio.md) are optional desktop alternatives: the player installs and operates the server and provides an already downloaded model and hardware; chat and consented JSON stay in-game. They are not cloud subscription entitlements and are not mandatory helpers. Neither has been tested or integrated.

| Path | Potential advantage | Qualification gate |
| --- | --- | --- |
| Official coding CLI | May use the player's existing eligible provider entitlement. | Prove personal billing, hosting permission and effective tool/hook isolation; the current experimental transport is not qualified. |
| Ollama local HTTP | Documented model discovery and streaming chat, without coding-agent tool orchestration. | Prove selected model actually runs locally; cloud can be enabled on the same server. Confirm permissions and cancellation. |
| LM Studio local HTTP | Documented model discovery and streaming chat, with player-controlled server and models. | Prove execution location, since LM Link can route to a remote machine; confirm commercial terms and cancellation. |

For either local client, never infer local-only processing from a loopback address. Require a verifiable local execution mode; otherwise disclose uncertainty and do not label the path local-only. No tools, shell execution, model downloads, cloud fallback, developer-funded keys or reads of personal credentials. Use dynamic model discovery and explicitly consented bounded context. Local model quality, memory/compute use, and licensing depend on the chosen model and hardware.

Recommended sequence: retain CLI research and fixture qualification; build a provider-neutral mocked HTTP contract for discovery, streaming, cancellation and scoped JSON, then have the owner explicitly run a server and already installed model for separate local verification. Do not install, start services, inspect user settings or run inference as part of research. Results must distinguish fixture, local real-model and paid cloud verification.
