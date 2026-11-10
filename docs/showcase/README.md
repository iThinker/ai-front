# Game showcases

> Legacy work. New development targets the [AI-front specification](../spec/README.md) and [standalone test app](../../apps/AIFront.TestApp/README.md). These game integrations will be rebuilt from that design later.

These mods demonstrate the reusable SDK in existing games; they are not separate product scopes. CLI access is the current priority. Every showcase defaults to an explicit offline fixture and requires a separate opt-in for experimental CLI use.

| Game | Implementation and verified result | Still required |
| --- | --- | --- |
| [Stardew Valley / SMAPI](../../mods/stardew-valley/README.md) | In-game menu, automatic approved JSON context and shared .NET controller. NuGet restore and project checks passed. | Installed game/SMAPI and `GamePath` to compile; then loading/UI/gameplay and account tests |
| [Terraria / tModLoader](../../mods/terraria/README.md) | First owned-game target. Compile/package pass with zero warnings/errors; Steam client log confirms mod loading. Visible chat button and Codex/Claude choices implemented. | Reproduce reported O failure, verify new button/configuration after reload, lifecycle and live account tests |
| [Minecraft Java / Fabric](../../mods/minecraft/README.md) | Java 1.21.11 mod builds; controller/fake-process checks pass; packaged JAR verified. Private single-player only. | Owned matching game, Fabric Loader/API, UI/gameplay and live account tests |

Installable development artifacts are local under `.local/showcase-artifacts/`. They contain this project's code, not game binaries. Do not treat a compiled package as a gameplay test or enable the CLI by default when distributing a test build.

The player reviews structured game state and guidance, enables sharing, and subsequent messages attach fresh values within that scope. Stop, Clear, revocation and closing suppress stale replies. Completed text turns are retained only in bounded memory; raw context snapshots are not stored in conversation history. No screenshots, game commands or multiplayer state access are required.

See [selection rationale](selection.md), [manual checks](manual-testing.md), [CLI setup](tools-and-live-testing.md) and the [CLI transport API](../../transports/dotnet/README.md).
