# Tools and live testing

This historical showcase targeted Steam Terraria/tModLoader. Five live synthetic Codex checks passed, including restored consent and advice grounded in game state. The latest UX changes still need in-game verification. The mod predates the active native Unity/Godot frontends; its evidence does not qualify them.

## Local setup reference

1. Build and stage the mod in a disposable tModLoader profile, then restart **tModLoader through Steam**. Set `-tmlsavedirectory "<absolute-path-to-test-profile>"` in Steam launch options. Launching vanilla Terraria will not load it. Reload or restart after replacing a mod file.
2. Enter a single-player world. Click the **AI Chat** button near the lower-left corner, or use **O**. Neither opens in the main menu or multiplayer. If the button is absent, check Workshop → Manage Mods for Game Chat Terraria Showcase and verify the active profile. The hotkey is editable under Controls → Keybindings → Toggle Game Chat.
3. Chat should fill the available width and pause single-player gameplay. The composer focuses immediately; **Enter** sends and **Escape** closes. Confirm NPCs and time stop, chat remains responsive, and normal gameplay resumes on close. An existing menu pause should remain intact.
4. Configure an eligible official client path before selecting a real provider. **Antigravity** and **Copilot** are historical test choices, subject to their current provider gates. **Settings** contains path editing, Claude and the fixture. Selection is remembered without sending an AI request. No credentials are stored in mod settings.
5. Game context is included automatically: ask `What should I do next?` or choose a quick question. No JSON review or sharing toggle is needed. A Thinking indicator and elapsed time should appear while waiting, with Stop available. Change health/gear after closing chat and confirm the next reply uses fresh state. Check scrollback, Clear, provider changes and interrupted connection checks using the [manual checklist](manual-testing.md).

Live tests require explicit authorization for the intended provider/account. Diagnostics and gaming tests require explicit live flags and are outside the offline suites. Current provider restrictions still apply; historical technical success is not release permission.

Computer-use capture and synthesized SDL input need separate checks. In the recorded macOS investigation, Steam's visible window belonged to **Steam Helper**; targeting its main process produced a misleading capture error. The game's unbundled process needed a local app wrapper for capture. Screenshot access did not establish synthesized input delivery. Configure operating-system permissions for your own tools rather than assuming a prepared machine.

See [provider research](../research/free-cli-options.md) for eligible routes; no subscription purchase is required for offline checks.

## Historical client evidence

- **Antigravity:** CLI 1.5.3 was inspected. Its false unavailable result was caused by help being printed to stderr; the corrected prompt-free capability check passes on the game's runtime. Preflight does not verify login or inference; the current release restriction remains decisive. See [limitations](../providers/antigravity-cli.md).
- **Copilot:** CLI 1.0.107 and its experimental adapter passed offline process tests. For separately authorized authentication checks, use `copilot login --web-flow` with your installed official client. Its own CLI may retain sessions; see [limitations](../providers/copilot-cli.md). No Copilot login or inference was performed by the agent.

Version/help preflight checks advertised flags only. They do not prove actual player billing, absence of managed hooks, provider distribution rights or game compatibility. The SDK supplies no developer billing credential and will not silently switch to another provider.
