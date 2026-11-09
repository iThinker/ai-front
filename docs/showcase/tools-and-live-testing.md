# Tools and live testing

The first end-to-end target is the owner's Steam Terraria/tModLoader installation with Codex. The tModLoader client log confirms that the earlier mod loaded in the isolated profile; it does not verify its controls. The installed Codex CLI reports a ChatGPT login. The owner has no Claude subscription, so Claude is optional and is not the setup path. No live inference request has been sent. The product remains a reusable multi-engine SDK.

## Owner setup

1. Restart **tModLoader through Steam**, using its existing launch option `-tmlsavedirectory "/Users/romant/Documents/Work/game_chat_plugin/.local/terraria-smoke"`. The rebuilt mod is already staged in that profile. Launching vanilla Terraria will not load it. Reloading/restarting is necessary after replacing a mod file.
2. Enter a single-player world. Click the **AI Chat** button near the lower-left corner, or use **O**. Neither opens in the main menu or multiplayer. If the button is absent, check Workshop → Manage Mods for Game Chat Terraria Showcase and verify the active profile. The hotkey is editable under Controls → Keybindings → Toggle Game Chat.
3. Test the **offline fixture** first: message entry, reply, Stop, Clear, Review/Share/Revoke and close/reopen. The button is a new fallback for the reported O failure; its runtime behavior has not yet been visually verified.
4. Choose **Use Codex**. The installed CLI path is prefilled in the isolated profile's client mod settings; other machines can set their own absolute path under this mod's configuration. No credentials are stored in these settings. There is no hosted backend: the mod launches the selected official CLI locally. The diagnostic recognizes this machine's ChatGPT login; missing/unknown/API-key login modes block Codex sends.
5. When ready to use your account allowance, send `Reply with exactly GAMECHAT_OK.` with sharing off. Then Review → Share and ask `What are my current and maximum health and mana? Use only the attached state.` Confirm the reply matches the preview. Change an in-game value, send again, revoke, and verify the [manual checklist](manual-testing.md). Automated live tests require explicit owner authorization; the diagnostics program's `codex --live` option sends two synthetic requests and is never enabled by default.

Computer Use currently fails with macOS ScreenCaptureKit error `-3811`, preventing automated Steam/menu/UI actions. Keep the display unlocked and allow the session host's Screen & System Audio Recording and Accessibility permissions to enable that testing. Headless checks and log inspection remain possible. Do not grant any provider account access to the SDK itself.

Claude is an optional experimental choice for players with an eligible Claude Code account; Claude Desktop login alone does not provide that entitlement. No Claude purchase is required for the Codex path. [Free CLI candidates](../research/free-cli-options.md) are researched separately; no additional provider installation is needed for this test.

Version/help preflight checks advertised flags only. They do not prove actual player billing, absence of managed hooks, provider distribution rights or game compatibility. The SDK supplies no developer billing credential and will not silently switch to another provider.
