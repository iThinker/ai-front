# Tools and live testing

The first end-to-end target is the owner's Steam Terraria/tModLoader installation with Codex. Four live CLI checks pass using the owner's ChatGPT login: exact text, JSON values, history and refreshed consented context. The tModLoader client log confirms mod loading, but the reported text-entry failure still needs in-game verification after reloading the staged fix. The owner has no Claude subscription, so Claude is optional. The product remains a reusable multi-engine SDK.

## Owner setup

1. Restart **tModLoader through Steam**, using its existing launch option `-tmlsavedirectory "/Users/romant/Documents/Work/game_chat_plugin/.local/terraria-smoke"`. The rebuilt mod is already staged in that profile. Launching vanilla Terraria will not load it. Reloading/restarting is necessary after replacing a mod file.
2. Enter a single-player world. Click the **AI Chat** button near the lower-left corner, or use **O**. Neither opens in the main menu or multiplayer. If the button is absent, check Workshop → Manage Mods for Game Chat Terraria Showcase and verify the active profile. The hotkey is editable under Controls → Keybindings → Toggle Game Chat.
3. Test the **offline fixture** first: message entry, reply, Stop, Clear, Review/Share/Revoke and close/reopen. The button is a new fallback for the reported O failure; its runtime behavior has not yet been visually verified.
4. Choose **Use Codex**. The installed CLI path is prefilled in the isolated profile's client mod settings; other machines can set their own absolute path under this mod's configuration. No credentials are stored in these settings. There is no hosted backend: the mod launches the selected official CLI locally. The diagnostic recognizes this machine's ChatGPT login; missing/unknown/API-key login modes block Codex sends.
5. Send `Reply with exactly GAMECHAT_OK.` with sharing off. Then Review → Share and ask `What are my current and maximum health and mana? Use only the attached state.` Confirm the reply matches the preview. Change an in-game value, send again, revoke, and verify the [manual checklist](manual-testing.md). The owner has authorized ongoing live Codex tests; do not ask again. Other providers still require authorization. The diagnostics program's `codex --live` and `codex --live-controller` options explicitly run synthetic tests; neither is enabled by default.

Computer control is already enabled for **Codex Computer Use** under macOS **Privacy & Security → Device Control and Data Access**. Steam's visible window belongs to **Steam Helper**; targeting its main process caused the misleading capture error. The game's unbundled process needed a local app wrapper for capture. Screenshot access does not prove that synthesized input reaches the game's SDL controls; record those tests separately. No additional accessibility setting is currently requested.

Claude is an optional experimental choice for players with an eligible Claude Code account; Claude Desktop login alone does not provide that entitlement. No Claude purchase is required for the Codex path. [Free CLI candidates](../research/free-cli-options.md) are researched separately; no additional provider installation is needed for this test.

## Other installed clients

- **Antigravity:** the Google-signed CLI is installed locally at `.local/tools/antigravity/agy` (1.5.3). Google documents shared sign-in with the desktop app, but an empty-input startup is not proof of account access. Strict permission settings were accepted; inherited hooks remain a separate concern. A one-message live connection test is awaiting authorization. See [provider status](../providers/antigravity-cli.md).
- **Copilot:** CLI 1.0.107 is installed at `.local/tools/copilot/bin/copilot`. Enable **Copilot Free** on the intended GitHub account if needed, then run `.local/tools/copilot/bin/copilot login --web-flow` from the repository root and complete the official browser flow. No API key or paid plan is required for the initial Free-tier test. No Copilot login or inference has been performed by the agent.

Version/help preflight checks advertised flags only. They do not prove actual player billing, absence of managed hooks, provider distribution rights or game compatibility. The SDK supplies no developer billing credential and will not silently switch to another provider.
