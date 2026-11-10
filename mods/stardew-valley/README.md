# Stardew Valley showcase

> Legacy experiment. This is not the current [AI-front reference architecture](../../docs/spec/README.md).

Source-only single-player SMAPI showcase. F8 opens an in-game panel when a world is loaded and no other menu is active. The default **OFFLINE FIXTURE** responds without AI or network access. Type a message and press Enter or click Send; Stop, Clear, Close, Escape and mouse-wheel scrolling are available. The showcase displays the latest prompt and response. The shared controller retains up to 20 completed turns and 64 KiB of serialized history in memory for later requests; Clear and Close erase it. Previous assistant replies may reflect context shared earlier, including after context sharing is revoked. Keyboard/mouse UI and text wrapping have not yet been tested in the game; controller support, accessibility and localization are not qualified.

The panel previews the bounded JSON fields (location, season, day, time, health and maximum health) and guidance. Scroll over the preview to see all fields and guidance; Allow context remains unavailable until the end has been displayed. Click it only after reviewing them. Scroll over the reply to browse it. On each consented send, the current raw context is sampled afresh on the game thread; raw context is not added to stored history and no current fields are sent without consent. Revoke stops capture and cancels the active request; to re-enable, click to refresh the preview, review it, then click again. Closing the panel, leaving/loading a save, or entering multiplayer closes the session and cancels work. No game data is changed. In-process game code can inspect memory; the SDK cannot isolate secrets or transcripts from a malicious host.

## Build and install

Requires a legitimately installed compatible Stardew Valley and SMAPI 4.x, a compatible .NET SDK and NuGet restore. Follow the [SMAPI mod guide](https://stardewvalleywiki.com/Modding:Modder_Guide), including setting `GamePath` if auto-detection fails. From the repository root run:

```sh
dotnet build mods/stardew-valley/GameChat.Stardew.csproj -p:GamePath="/path/to/game"
```

ModBuildConfig normally installs the build to the game's Mods directory and creates a zip; otherwise install the resulting mod directory, including its manifest and shared library dependencies, in `Mods`. Do not redistribute game assemblies. Start the game via SMAPI in a new single-player test world. Use [manual verification](../../docs/showcase/manual-testing.md). This source has **not been compiled or run**: the game and its reference assemblies were absent from the checked default paths, a build using Unity’s bundled .NET SDK restored dependencies but stopped because ModBuildConfig could not find the game folder. The game APIs and UI remain unverified. No save, login or live inference was accessed.

## Experimental CLI

The fixture requires no setup. The optional CLI path is **experimental and unqualified for distribution**: its terms, effective tool isolation, funding and platform behavior remain unresolved. Do not enable it for live inference until the owner independently confirms those conditions and accepts any player account charges. After SMAPI generates `config.json`, `ExperimentalCli` defaults to `false`; the owner may set it to `true` and set `CliPath` to the absolute path of their own installed official Claude Code executable. The menu checks the executable version and required flags asynchronously before enabling Send; this is not proof of account funding, provider permission, or effective tool isolation. Missing or unsupported CLI status directs the player to the [official setup](https://code.claude.com/docs/en/setup). No credential is read or copied. The mod delegates commands and process controls to the shared transport; see its [limitations](../../transports/dotnet/README.md). No fallback to a developer-funded key is provided.
