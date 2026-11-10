# AI-front

AI-front is a reusable frontend for personal subscription-based AI services. Users connect their own eligible accounts; AI-front and the embedding application's developer do not fund inference. The current focus is a test app and a specification that future frontends can implement.

Start with the [specification](docs/spec/README.md), [product brief](docs/PRODUCT.md) and [test app](apps/AIFront.TestApp/README.md). The app implements provider selection, setup instructions, chat with waiting/Stop/error/Retry, and Settings. Its context editor and simulated responses are development tools outside the AI-front UI.

**Status:** the reference app builds, focused core and headless browser tests pass, and one authorized Codex request through the new app returned the supplied synthetic application context correctly. This is a working proof of concept, not production or cross-platform qualification. [Progress](docs/PROGRESS.md) distinguishes fixture, visual and live evidence.

## Layout

| Folder | Purpose |
| --- | --- |
| [src/AIFront.Core/](src/AIFront.Core) | UI-independent ViewModel and public integration contracts |
| [src/AIFront.Providers.Cli/](src/AIFront.Providers.Cli) | Bridge to existing provider client adapters |
| [apps/AIFront.TestApp/](apps/AIFront.TestApp) | Local browser test bed and development controls |
| [tests/](tests) | Core and headless browser acceptance checks |
| [transports/](transports) | Reused CLI adapters and earlier transport evidence |
| [engines/](engines) / [mods/](mods) | Legacy experiments; rebuild from the AI-front spec later |
| [companion/](companion) | Historical companion research prototype |
| [scripts/](scripts) | Local verification and packaging tools |
| [docs/](docs) | Product contract, current plan, research and qualification |

## Run the test app

With a .NET 8 SDK available:

```sh
./scripts/run-aifront.sh
```

Open [the local test app](http://127.0.0.1:5187/). It starts in clearly labeled offline fixture mode. The VS Code task **AI-front: Run test app** runs the same launcher. The loopback web host is test infrastructure; production frontends do not have to use it.

## Verify locally

Run `dotnet run --project tests/AIFront.Core.Tests` for focused offline core checks. [Browser-test instructions](docs/testing/aifront.md) cover repeatable headless acceptance. Live testing is separate and explicit; default tests do not spend AI allowance.

Earlier Unity, Godot and mod verification remains available as legacy evidence. Those examples are not the current reference architecture.

## Project information

- [AI-front specification](docs/spec/README.md) and [decisions](docs/spec/decisions.md)
- [Execution plan](docs/PLAN.md) and [progress](docs/PROGRESS.md)
- [Development and continuation](docs/DEVELOPMENT.md)
- [Contribution guide](CONTRIBUTING.md) and [security/privacy](SECURITY.md)
- [Provider research](docs/providers/README.md)
