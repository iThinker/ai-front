# Game Chat

Game Chat is a reusable multi-engine plugin/SDK for independent game developers. Players use their own eligible AI accounts or subscriptions; game developers and the SDK vendor do not fund player requests. Provider access and distribution still need qualification. See the [product brief](docs/PRODUCT.md).

Chat stays in the game and, with player consent, automatically includes selected structured JSON state. The current priority is a player-installed official CLI, without an SDK-operated relay or shared billable secret. Aggregators, direct account integration and local models remain alternatives; outreach is deferred.

**Current status:** engine bindings, shared experimental CLI transports and three [game showcases](docs/showcase/README.md) are implemented. Terraria and Minecraft development mods build; Stardew needs the game's reference assemblies. Terraria's client log confirms the mod loaded, but the reported hotkey failure still needs GUI verification. A visible chat button and Codex adapter are now implemented; offline checks pass and the installed CLI reports a ChatGPT login. No showcase has been played by the agent and no live AI request has been sent. The earlier [companion](companion/README.md) is retained as research infrastructure. See [features](docs/FEATURES.md), [progress](docs/PROGRESS.md) and the [privacy boundary](SECURITY.md).

## Layout

| Folder | Purpose |
| --- | --- |
| [engines/](engines) | Unity, Godot and Unreal bindings and engine examples |
| [transports/](transports) | Reusable .NET and Java desktop client transports/controllers |
| [mods/](mods) | Stardew Valley, Terraria and Minecraft showcase adapters |
| [companion/](companion) | Historical companion research prototype |
| [scripts/](scripts) | Local verification and packaging tools |
| [docs/](docs) | Product contract, current plan, research and qualification |

## Try the Unity sample

Open [engines/unity/example](engines/unity/example) in Unity 6000.6 or later and run the demo scene. It uses an offline fixture without sign-in or inference. The [Unity package guide](engines/unity/com.ithinker.gamechat/README.md) describes integration and the legacy companion launcher. For other engines, see [engine status](docs/engines/expansion.md).

## Verify locally

```sh
.venv/bin/python scripts/verify.py
.venv/bin/python scripts/verify.py --unity
```

The first command runs offline Python tests and package syntax checks. The second also runs Unity EditMode tests and requires an installed, activated editor. Pass `--unity-editor /absolute/path/to/Unity` or set `UNITY_EDITOR` when automatic macOS discovery is unsuitable. Tests do not log in to a provider or spend AI credits. Results from this machine are recorded in [progress](docs/PROGRESS.md).

The [.NET transport](transports/dotnet/README.md) and [Minecraft showcase](mods/minecraft/README.md) document their offline process/controller checks. [Live-test setup](docs/showcase/tools-and-live-testing.md) lists the game installations and account action still required.

## Project information

- [Requirements and research](docs/REQUIREMENTS.md)
- [Execution plan](docs/PLAN.md) and [progress](docs/PROGRESS.md)
- [Development and continuation](docs/DEVELOPMENT.md)
- [Contribution guide](CONTRIBUTING.md) and [security/privacy](SECURITY.md)
- [Asset Store release requirements](docs/release/asset-store.md)
