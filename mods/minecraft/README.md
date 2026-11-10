# Minecraft Java showcase

> Legacy experiment. This is not the current [AI-front reference architecture](../../docs/spec/README.md).

Client-only Fabric mod for Minecraft Java Edition **1.21.11**, Fabric Loader **0.20.1**, Fabric API **0.141.6+1.21.11**, Java **21**. Build with Loom 1.19.4 and JDK 25. The default is an offline fixture, not provider authentication or a verified product integration. The reusable SDK remains engine- and provider-neutral.

With an owned Minecraft Java installation, install the matching Fabric Loader and Fabric API, then put the built mod JAR in the Minecraft `mods` directory. Open a private single-player world and press F8. Publishing the world to LAN closes chat and stops capture. Type a message and use Send, Stop or Clear. Preview shows local player health, food and coordinates plus guidance; Approve explicitly permits automatic refresh before each send, and Revoke stops capture. Closing chat clears state. No multiplayer state is read and no gameplay is changed.

## Experimental CLI option

After opening the screen once, edit `config/gamechat.properties` in the Minecraft directory to set `mode=claude` and `claudePath` to the absolute path of the player's installed official Claude Code executable. Restart or reopen the screen. The mode is optional and experimental; the player handles their own CLI installation and authentication. The screen reports whether the CLI supports the required flags and disables Send while checking or if unavailable. Each message, approved context, and up to 20 completed conversation turns are passed on stdin to a separate process. History is kept in memory only, bounded to 64 KiB as JSON, and cleared with Clear or when chat closes. Failed and cancelled replies are excluded; past context snapshots are not stored in history. Revert to `mode=offline` for the fixture.

This prototype is **unverified for distribution or production**. Provider hosting terms, effective tool isolation, and funding require review; CLI authentication may use more than one mechanism and player-owned funding cannot be guaranteed. Managed settings may still run hooks. The transport does not inspect credentials or inherit API-key environment variables. No live AI request has been made during development.

Build and run fake-process/controller checks with `./gradlew build` under JDK 25. Loom retrieves official development dependencies; the remapped JAR is in `build/libs`. No game files or credentials are included. Gameplay and UI have not been verified in an owned game.

References: [Fabric setup](https://docs.fabricmc.net/develop/getting-started/creating-a-project), [Fabric Loom](https://docs.fabricmc.net/develop/loom/), [installing Fabric mods](https://docs.fabricmc.net/players/installing-mods), [Claude Code legal and compliance](https://code.claude.com/docs/en/legal-and-compliance).
