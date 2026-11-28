# Human Disclaimer

Do not edit this section with AI.

The main goal of the project was to leverage user AI subscription outside vendor apps. Unfortunately it turned out to be not that simple. Most providers just don't have a simple way to do that. And if there is some way, it is usually somehow constrained. Fine for internal use, but not so much for wide audience. See [docs/providers](docs/providers) for more info. Hopefully it becomes for often in the future.

All the work is done via ChatGPT Astra xhigh or max and whatever subagents it used.

# AI-front research and integration guidance

A collection of research, limitations and implementation guidance for developers who want to embed an AI frontend in their application using the user's own subscription or entitlement. The central constraint is **no inference liability for AI-front or the embedding developer**.

The repository separates what a provider permits, what an account pays for, and what has actually been tested. Restricted and unusable routes stay documented, with conditions that would make them worth revisiting. No provider is universally approved for every host, workload or distribution model.

## Start here

1. [Research framework](docs/research/provider-framework.md): what to investigate before installing a client or writing an adapter.
2. [Provider and route catalog](docs/providers/README.md): separate dossiers for direct account access, official clients, aggregators and local alternatives.
3. [Owner test shortlist](docs/testing/provider-owner-checks.md): worthwhile installs/sign-ups, what each would establish, and what to skip.
4. [Portable AI-front blueprint](docs/spec/README.md): authentication, context, response normalization, lifecycle, platform and frontend contracts.
5. [Progress and evidence](docs/PROGRESS.md): current results, versions, unresolved gates and safe handoff.
6. [Engine expansion](docs/engines/expansion.md) and [publishing preparation](docs/release/publishing.md): Unreal/Roblox feasibility, additional targets and store accounts.

Use the [provider template](docs/providers/TEMPLATE.md) for a new investigation. Do not infer service permission from an open-source SDK, included API usage from a consumer login, or commercial eligibility from a working prototype. An approved API may consume the user's plan; a CLI may still violate the intended deployment's terms.

## Reference implementation

The [test app](apps/AIFront.TestApp/README.md), core and adapters provide executable evidence for the guidance. They are not the repo's primary product, a required backend, or a claim that every researched route is implemented. Tests default to offline fixtures. Current evidence includes direct ChatGPT account setup, saved-account reuse, normalized rich/plain responses and scoped desktop CLI experiments; each provider guide states its limits.

[Unity](engines/unity/com.ithinker.gamechat/README.md) and [Godot](engines/godot/README.md) now offer direct ChatGPT sign-in on macOS without a provider CLI or additional AI-front runtime. Existing CLI connections remain available. Native/offline evidence, live-account limits and host eligibility are separate; see [engine qualification](docs/testing/engine-e2e.md). macOS Godot tests use a [quiet crash guard](scripts/godot-test/README.md).

With a .NET 8 SDK on PATH (or selected with `AIFRONT_DOTNET`), run `./scripts/run-aifront.sh` and open [the local app](http://127.0.0.1:5187/). Windows uses [run-aifront.ps1](scripts/run-aifront.ps1). See [test instructions](docs/testing/aifront.md) for checks; no provider login is needed for offline tests. Use a separate port and settings file if another session is already running.

## Layout

| Location | Purpose |
| --- | --- |
| [docs/providers/](docs/providers) | Current route-specific findings and limitations |
| [docs/research/](docs/research) | Framework, comparative investigations and dated historical reports |
| [docs/spec/](docs/spec) | Portable integration blueprint |
| [docs/testing/](docs/testing) | Reproducible evidence, owner checks and platform qualification |
| [src/](src), [apps/](apps), [tests/](tests) | Reference code, sample app and focused tests |
| [transports/](transports) | Existing client adapters and their technical evidence |
| [engines/](engines) | Native Unity/Godot reference frontends; Unreal build preparation and historical binding |
| [mods/](mods), [companion/](companion) | Historical experiments |

Outreach remains deferred. No paid cloud infrastructure is required for this research. See [public release readiness](docs/release/public-readiness.md) before publishing, and [security boundaries](SECURITY.md), [plan](docs/PLAN.md) and [development guidance](docs/DEVELOPMENT.md) for contribution constraints.

## License

Original project code and documentation are licensed under the [MIT License](LICENSE). Third-party components retain their own licenses and notices; provider service terms apply separately.
