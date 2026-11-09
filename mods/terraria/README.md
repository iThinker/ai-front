# Terraria showcase

This is an example of the reusable Game Chat SDK in Terraria, not the product's scope. It targets desktop single-player tModLoader. The panel defaults to an **offline fixture**; it does not sign in or infer. It remembers the last successfully selected provider and checks it on startup without sending a message. The experimental Codex, Antigravity, Copilot and Claude CLI options require the player to enter an existing absolute executable path and select a provider. Codex requires a ChatGPT login; API-key mode is unavailable. It is not qualified for distribution or production: provider permission, tool isolation and player-owned billing remain unresolved. See [transport limitations](../../transports/dotnet/README.md). Do not use live inference without owner authorization.

## Build and install

The source compiled without warnings against the official tModLoader v2026.09.3.1 release assemblies and .NET 8 SDK. The official headless builder also produced a local `GameChatTerraria.tmod` under `.local/showcase-artifacts/` containing the mod and shared transport. This local artifact is not committed. A Steam tModLoader client loaded the mod in an isolated profile; the panel and gameplay still need verification. A legitimate local Terraria installation and compatible current stable [tModLoader](https://github.com/tModLoader/tModLoader) are required to build and run the mod in-game, as is a .NET SDK capable of building the transport's target framework. Check the installed tModLoader version against the [stable API](https://docs.tmodloader.net/docs/stable/) before adapting it. Follow the [official ExampleMod instructions](https://github.com/tModLoader/tModLoader/tree/stable/ExampleMod) to locate `ModSources` and build mods in-game.

1. Build the shared library from the repository root: `dotnet build transports/dotnet/GameChat.Cli/GameChat.Cli.csproj -c Release -f net8.0`.
2. Copy the [GameChatTerraria](GameChatTerraria) folder into the tModLoader `ModSources` directory. Create `GameChatTerraria/lib` there and copy `GameChat.Cli.dll` from the `Release/net8.0` build output into it. The declared `dllReferences` follows the [tModLoader build format](https://github.com/tModLoader/tModLoader/wiki/build.txt). Do not copy Terraria or tModLoader binaries into this repository.
3. In tModLoader, open Workshop → Develop Mods, build and reload Game Chat Terraria Showcase, enable it, and start a single-player world. Resolve any version-specific build errors against the installed stable API.

Launch **tModLoader**, not vanilla Terraria, enable and reload Game Chat Terraria Showcase, and enter a single-player world. Click **AI Chat** near the lower-left corner or press **O** to open chat; use Escape or Close to close it. If it does not open, check Settings → Controls → Keybindings for “Toggle Game Chat”, assign an unused key, and try again after closing any active text field. The panel does not open in menus or multiplayer. Type a message and select Send for the fixture response. View JSON displays the complete snapshot and guidance. Share opens the review and, after scrolling to the end, enables sharing; each subsequent send captures game/version identity, spoiler preference, health, mana, biome, depth, difficulty, time of day, held item, hotbar, equipment and progression flags. The world continues running while chat is open. The context excludes names, seed, chat and screenshots. Sharing is off by default. Closing stops capture; the approved scope is saved per provider and checked again on reopening or reselection, including after a restart. A changed scope or guidance clears the saved approval. Changing provider requires that provider’s own approval. Revoke clears the current provider’s approval. Revoke, close, world exit, or changing provider stops the active request and active sharing. Stop cancels a reply; Clear removes the displayed reply. No game command or gameplay write is exposed. The panel is English-only and its layout and accessibility remain unqualified.

Set an optional provider executable path in the Game Chat Client mod settings to prefill the path field, or enter a path in the panel. Selecting a CLI is a separate explicit opt-in; Antigravity and Copilot login status is not verified by preflight. If a selection is unavailable, Send stays disabled until a ready provider or the offline fixture is selected. The player installs and authenticates the official CLI independently; selecting its path does not establish provider eligibility or safe tool isolation. Messages and consented context leave the game when a CLI request is sent. No API key is requested by the mod.

For a reference-only compile without starting the game, unpack the [official tModLoader release](https://github.com/tModLoader/tModLoader/releases/tag/v2026.09.3.1) and run:

```sh
dotnet build mods/terraria/Compile.csproj -p:TmlReferenceDir=/absolute/path/to/unpacked/tModLoader
```

This imports the release's `tMLMod.targets` and references the shared transport project; it checks compilation only, not tModLoader packaging, loading, UI or gameplay.

To compile and package the local development artifact with the official headless builder, run `mods/terraria/build-package.sh /absolute/path/to/dotnet /absolute/path/to/tModLoader-release`. The first path must be a .NET 8 SDK executable. The script stages current sources and the .NET 8 transport in a temporary directory, writes the artifact to `.local/showcase-artifacts/`, and records the build and hash in `.local/test-results/terraria-package.log`.

### Isolated local check

To keep the test's mods, players and worlds separate from existing tModLoader saves, use an empty absolute directory with the official launcher's `-tmlsavedirectory` option. Place the compatible built `GameChatTerraria.tmod` in its `Mods` subdirectory and write `["GameChatTerraria"]` to `Mods/enabled.json`, then launch the client with that option. Create a new test character and world inside the isolated directory. The launcher may install its required .NET runtime.

For this local checkout, `mods/terraria/prepare-isolated.sh` stages the built artifact in a marked `.local/terraria-smoke` profile and prints the Steam launch option. Install the free tModLoader through Steam, check that its version matches the artifact, and paste that option into tModLoader Properties → General → Launch Options before starting it through Steam. The script overwrites this profile's mod and enabled list on each run; it refuses an existing unmarked directory. Remove the launch option to return to the usual profile.

The official v2026.09.3.1 dedicated server started with `-nosteam` and an isolated save directory and discovered this package. The mod is client-only, so the server does not load it; this check does not establish that the client, panel or game works.

## Manual checks after building

- Confirm the input takes focus on open and after Send; Enter sends only to this panel, Escape closes it, and movement and item controls resume after closing or leaving the world. Confirm fixture response, Stop and Clear.
- Scroll the complete conversation and complete JSON preview, including guidance; check that approval is blocked until the end and provider changes revoke consent. Check the spoiler preference and suggested questions.
- Review and approve context, change health or mana, and confirm the next consented request captures the new values. Revoke and confirm later requests carry no context.
- Close and reopen while a provider check is pending; confirm the check restarts and the draft remains. Close, change provider or exit the world during a response; confirm no late reply appears. Confirm the panel does not open in multiplayer.
- Check UI scaling, mouse and keyboard focus, long messages and errors on each intended desktop target. CLI checks require explicit owner action and resolved provider and billing gates.

The UI hook and keybind follow the official [ModSystem](https://docs.tmodloader.net/docs/stable/class_mod_system.html), [KeybindLoader](https://docs.tmodloader.net/docs/stable/class_keybind_loader.html), and [stable ExampleMod UI](https://github.com/tModLoader/tModLoader/blob/stable/ExampleMod/Common/UI/ExampleResourceUI/ExampleResourceBar.cs) documentation.
