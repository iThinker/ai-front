# Tools and live testing

The first end-to-end target is the owner's Steam Terraria/tModLoader installation. The owner reports that Codex chat worked, and five live synthetic Codex checks pass, including restored consent and useful advice grounded in game state. The latest UX changes still need in-game verification. This mod is a showcase of the reusable multi-engine SDK.

## Owner setup

1. Restart **tModLoader through Steam**, using its existing launch option `-tmlsavedirectory "/Users/romant/Documents/Work/game_chat_plugin/.local/terraria-smoke"`. The rebuilt mod is already staged in that profile. Launching vanilla Terraria will not load it. Reloading/restarting is necessary after replacing a mod file.
2. Enter a single-player world. Click the **AI Chat** button near the lower-left corner, or use **O**. Neither opens in the main menu or multiplayer. If the button is absent, check Workshop → Manage Mods for Game Chat Terraria Showcase and verify the active profile. The hotkey is editable under Controls → Keybindings → Toggle Game Chat.
3. Chat should fill the available width and pause single-player gameplay. The composer focuses immediately; **Enter** sends and **Escape** closes. Confirm NPCs and time stop, chat remains responsive, and normal gameplay resumes on close. An existing menu pause should remain intact.
4. The local profile starts with **Codex**. **Antigravity** and **Copilot** are test choices with their installed paths prefilled. **Settings** contains path editing, Claude and the fixture. Selection is remembered without sending an AI request. No credentials are stored in mod settings.
5. Game context is included automatically: ask `What should I do next?` or choose a quick question. No JSON review or sharing toggle is needed. A Thinking indicator and elapsed time should appear while waiting, with Stop available. Change health/gear after closing chat and confirm the next reply uses fresh state. Check scrollback, Clear, provider changes and interrupted connection checks using the [manual checklist](manual-testing.md).

The owner has authorized ongoing live Codex tests; do not ask again. Other providers' live requests remain owner-initiated. Diagnostics and gaming tests require explicit live flags and are outside the offline suites.

Computer control is already enabled for **Codex Computer Use** under macOS **Privacy & Security → Device Control and Data Access**. Steam's visible window belongs to **Steam Helper**; targeting its main process caused the misleading capture error. The game's unbundled process needed a local app wrapper for capture. Screenshot access does not prove that synthesized input reaches the game's SDL controls; record those tests separately. No additional accessibility setting is currently requested.

Claude is under Settings because the owner has no eligible subscription; no Claude purchase is required. [Provider research](../research/free-cli-options.md) records the other options.

## Other installed clients

- **Antigravity:** CLI 1.5.3 is installed at `.local/tools/antigravity/agy`. Its false unavailable result was caused by help being printed to stderr; the corrected prompt-free capability check passes on the game's runtime. Click its button, then Send to test your account. Preflight does not verify login or inference. See [limitations](../providers/antigravity-cli.md).
- **Copilot:** CLI 1.0.107 is installed at `.local/tools/copilot/bin/copilot` and its experimental adapter passes offline process tests. Enable Copilot Free if needed, then run `.local/tools/copilot/bin/copilot login --web-flow` from the repository root. Click its provider button to test. Its own CLI may retain sessions; see [limitations](../providers/copilot-cli.md). No Copilot login or inference was performed by the agent.

Version/help preflight checks advertised flags only. They do not prove actual player billing, absence of managed hooks, provider distribution rights or game compatibility. The SDK supplies no developer billing credential and will not silently switch to another provider.
