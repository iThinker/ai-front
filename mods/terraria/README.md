# Terraria showcase

This is an example of the reusable Game Chat SDK in Terraria, not the product's scope. It targets desktop single-player tModLoader. The panel defaults to an **offline fixture**; it does not sign in or infer. The experimental Claude CLI option runs only after the player enters an existing absolute executable path and selects it. It is not qualified for distribution or production: provider permission, tool isolation and player-owned billing remain unresolved. See [transport limitations](../../transports/dotnet/README.md). Do not use live inference without owner authorization.

## Build and install

The source compiled without warnings against the official tModLoader v2026.09.3.1 release assemblies and .NET 8 SDK. The official headless builder also produced a local `GameChatTerraria.tmod` under `.local/showcase-artifacts/` containing the mod and shared transport. This local artifact is not committed and has **not been loaded or run in a game**. A legitimate local Terraria installation and compatible current stable [tModLoader](https://github.com/tModLoader/tModLoader) are required to build and run the mod in-game, as is a .NET SDK capable of building the transport's target framework. Check the installed tModLoader version against the [stable API](https://docs.tmodloader.net/docs/stable/) before adapting it. Follow the [official ExampleMod instructions](https://github.com/tModLoader/tModLoader/tree/stable/ExampleMod) to locate `ModSources` and build mods in-game.

1. Build the shared library from the repository root: `dotnet build transports/dotnet/GameChat.Cli/GameChat.Cli.csproj -c Release`.
2. Copy the [GameChatTerraria](GameChatTerraria) folder into the tModLoader `ModSources` directory. Create `GameChatTerraria/lib` there and copy the resulting `GameChat.Cli.dll` from the build output into it. The declared `dllReferences` follows the [tModLoader build format](https://github.com/tModLoader/tModLoader/wiki/build.txt). Do not copy Terraria or tModLoader binaries into this repository.
3. In tModLoader, open Workshop → Develop Mods, build and reload Game Chat Terraria Showcase, enable it, and start a single-player world. Resolve any version-specific build errors against the installed stable API.

Press **O** (rebindable under controls) to open or close chat. Type a message and select Send for the fixture response. Review displays the exact JSON snapshot and guidance. Share opts in; each subsequent send automatically captures current health, maximum health, mana and maximum mana. Revoke, close, world exit, or changing provider stops the active request and revokes sharing. Stop cancels a reply; Clear removes the displayed reply. No game command or gameplay write is exposed. The panel is English-only and its layout and accessibility remain unqualified.

The CLI option is a separate explicit opt-in. The player installs and authenticates the official CLI independently; selecting its path does not establish provider eligibility or safe tool isolation. Messages and consented context leave the game when a CLI request is sent. No API key is requested by the mod.

For a reference-only compile without starting the game, unpack the [official tModLoader release](https://github.com/tModLoader/tModLoader/releases/tag/v2026.09.3.1) and run:

```sh
dotnet build mods/terraria/Compile.csproj -p:TmlReferenceDir=/absolute/path/to/unpacked/tModLoader
```

This imports the release's `tMLMod.targets` and references the shared transport project; it checks compilation only, not tModLoader packaging, loading, UI or gameplay.

## Manual checks after building

- Confirm fixture response, message entry, Stop, Clear and close/reopen without a provider login.
- Review and approve context, change health or mana, and confirm the next consented request captures the new values. Revoke and confirm later requests carry no context.
- Close, change provider or exit the world during a response; confirm no late reply appears. Confirm the panel does not open in multiplayer.
- Check UI scaling, mouse and keyboard focus, long messages and errors on each intended desktop target. CLI checks require explicit owner action and resolved provider and billing gates.

The UI hook and keybind follow the official [ModSystem](https://docs.tmodloader.net/docs/stable/class_mod_system.html), [KeybindLoader](https://docs.tmodloader.net/docs/stable/class_keybind_loader.html), and [stable ExampleMod UI](https://github.com/tModLoader/tModLoader/blob/stable/ExampleMod/Common/UI/ExampleResourceUI/ExampleResourceBar.cs) documentation.
