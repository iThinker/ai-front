# Tools and live testing

Development tools were installed locally where possible: .NET SDK, JDK/Gradle, official mod-loader references and Claude Code. No game was purchased or launched, no provider account was inspected, and no live inference request was sent.

## Owner setup

1. Install an owned showcase game and the matching loader, or provide its existing path. The strongest first test is Stardew Valley with SMAPI; Terraria/tModLoader and Minecraft/Fabric already have compiled development artifacts. Their guides specify versions and installation steps.
2. For the current experimental backend, sign into the verified local Claude Code client yourself. From the repository root:

   ```sh
   .local/tools/claude-inspect/claude auth login
   ```

   This is a local inspected binary, not a system-wide installation. The SDK does not run login or read/copy its credentials. Its official source checksum and macOS signature were verified. Check the provider's account and usage settings before enabling live inference.
3. First load the mod in a fresh private test world using **offline fixture mode**. Check UI, context review/revocation, cancellation, resizing and close/reopen. Avoid valuable saves for initial validation.
4. Enable the experimental CLI only when ready to use the selected account's allowance. Start with a short non-sensitive prompt, then a bounded game-state snapshot. Record results using the [manual checklist](manual-testing.md), without recording credentials or private conversations.

Codex is present and has a read-only compatibility diagnostic. It is not enabled as a chat backend because the complete effective tool/managed-policy boundary remains unverified; this is a qualification gap, not a claim that the CLI cannot chat. Gemini and other clients do not need to be installed for the first showcase.

Version/help preflight checks advertised flags only. They do not prove actual player billing, absence of managed hooks, provider distribution rights or game compatibility. The SDK supplies no developer billing credential and will not silently switch to another provider.
