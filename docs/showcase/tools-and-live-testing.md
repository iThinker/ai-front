# Tools and live testing

The first end-to-end target is the owner's installed Steam copy of Terraria. Development tools, official tModLoader references and an inspected Claude Code binary are available locally. No live inference request has been sent. The product remains a reusable multi-engine SDK; this game supplies the first runtime acceptance test.

## Owner setup

1. Install the free [tModLoader Steam app](https://store.steampowered.com/app/1281930/tModLoader/) alongside Terraria, and keep Steam signed in. Terraria is installed on this machine; tModLoader's Steam installation was not found. Use the [Terraria guide](../../mods/terraria/README.md) to stage the development mod in an isolated test profile and launch it. A direct downloaded-client attempt stopped at Steam authentication before mod loading; a dedicated-server start does not exercise this client-only mod.
2. **Claude Desktop and Claude Code have separate login state.** The read-only CLI check reported logged out. There is no hosted backend to deploy: the mod starts the player-selected official CLI locally. Sign in from a terminal:

   ```sh
   cd /Users/romant/Documents/Work/game_chat_plugin
   .local/tools/claude-inspect/claude auth login
   ```

   Use your personal Claude subscription account. This is a local inspected binary, not a system-wide installation. Its official checksum and macOS signature were verified. The SDK does not run login or read/copy its credential storage. Readiness checks ask the CLI for status and retain only a login boolean and whitelisted auth mode. Check the provider's account and usage settings before enabling live inference.
3. First load the mod in a fresh private test world using **offline fixture mode**. Check UI, context review/revocation, cancellation, resizing and close/reopen. Avoid valuable saves for initial validation.
4. In the chat panel, enter `/Users/romant/Documents/Work/game_chat_plugin/.local/tools/claude-inspect/claude` as the executable path and select the experimental CLI. Missing or unknown login state leaves Send disabled with guidance. Sign in outside the game and reselect to check again. Do not select Claude Desktop's app bundle.
5. Only when ready to use your account's allowance, send `Reply with exactly GAMECHAT_OK.` with sharing off. Then Review → Share and ask `What are my current and maximum health and mana? Use only the attached state.` Confirm the reply matches the preview. Change an in-game value, send again, revoke, and verify the [manual checklist](manual-testing.md). The player initiates live requests; automated live tests need explicit owner authorization.

Computer Use currently reports missing permissions, preventing automated Steam/menu/UI actions. Headless checks and log inspection remain possible. Enable computer control if you want the agent to operate the local game; otherwise use the manual steps above. Do not grant any provider account access to the SDK itself.

Codex is present and has a read-only compatibility diagnostic. It is not enabled as a chat backend because the complete effective tool/managed-policy boundary remains unverified; this is a qualification gap, not a claim that the CLI cannot chat. Gemini and other clients do not need to be installed for the first showcase.

Version/help preflight checks advertised flags only. They do not prove actual player billing, absence of managed hooks, provider distribution rights or game compatibility. The SDK supplies no developer billing credential and will not silently switch to another provider.
