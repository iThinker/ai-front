# AI-front

AI-front is a reusable frontend for personal subscription-based AI services. Users connect their own eligible accounts; AI-front and the embedding application's developer do not fund inference. The primary deliverable is a portable implementation blueprint, validated by a test app, for building frontends in other systems.

Start with the [frontend blueprint](docs/spec/frontend-blueprint.md), [specification index](docs/spec/README.md) and [test app](apps/AIFront.TestApp/README.md). The contracts cover interaction, normalized rich/plain responses, provider onboarding and execution platforms. The app implements the provider/setup/chat/settings flow; mode, context and fixture controls live in a separate developer pane.

**Status:** Direct ChatGPT sign-in is implemented. macOS and Windows ARM64 pass 24 provider scenarios, core checks, 14 browser journeys and isolated native credential-storage checks. The real browser flow reached OpenAI consent; direct-route inference awaits owner authorization. Earlier CLI live results are separate evidence. [Progress](docs/PROGRESS.md) and [provider qualification](docs/providers/README.md) record platform and distribution limits.

## Layout

| Folder | Purpose |
| --- | --- |
| [src/AIFront.Core/](src/AIFront.Core) | UI-independent ViewModel and public integration contracts |
| [src/AIFront.Providers.Cli/](src/AIFront.Providers.Cli) | Bridge to existing provider client adapters |
| [src/AIFront.Providers.ChatGpt/](src/AIFront.Providers.ChatGpt) | Direct browser sign-in and user-funded ChatGPT plan access |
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

Windows uses [run-aifront.ps1](scripts/run-aifront.ps1); the VS Code tasks select that launcher automatically. The [Windows VM guide](docs/testing/windows-vm.md) includes OS setup, native test commands and the guest-agent handoff. The **AI-front: Review preview** task uses port 5188 to preserve an existing test session on 5187.

## Verify locally

Run `dotnet run --project tests/AIFront.Core.Tests` for focused offline core checks. [Browser-test instructions](docs/testing/aifront.md) cover repeatable headless acceptance. Live testing is separate and explicit; default tests do not spend AI allowance.

The [ChatGPT sign-in option](docs/providers/chatgpt-sign-in.md) uses an app-specific browser connection without a CLI installation or developer API key. In the test app choose **Your accounts → ChatGPT → Continue with ChatGPT**. The provider guide distinguishes local personal-project eligibility from paid or hosted distribution.

Earlier Unity, Godot and mod verification remains available as legacy evidence. Those examples are not the current reference architecture.

## Project information

- [AI-front specification](docs/spec/README.md) and [decisions](docs/spec/decisions.md)
- [Execution plan](docs/PLAN.md) and [progress](docs/PROGRESS.md)
- [Development and continuation](docs/DEVELOPMENT.md)
- [Contribution guide](CONTRIBUTING.md) and [security/privacy](SECURITY.md)
- [Provider research](docs/providers/README.md)
