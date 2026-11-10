# AI-front specification

**Version 0.2 — working implementation blueprint.** The primary deliverable is guidance for building AI-fronts in other systems. Validate and refine these contracts through the test app before implementing production frontends. The [product brief](../PRODUCT.md) defines scope and funding constraints.

Start with the [frontend blueprint](frontend-blueprint.md), then the interaction, response and platform contracts. A new provider also follows the onboarding gate below. Evidence and unresolved decisions are part of the blueprint, not implied by a successful demo.

| Document | Purpose |
| --- | --- |
| [Frontend blueprint](frontend-blueprint.md) | Implementation recipe, responsibilities and qualification for another host/rendering system |
| [Interaction](interaction.md) | Screens, navigation, waiting, retry and cancellation |
| [Architecture](architecture.md) | Components, host boundaries, state and persistence |
| [Contracts](contracts.md) | Public provider, context and settings interfaces |
| [Response content](content.md) | JSON extraction, rich content, portable plain fallback and safe rendering |
| [Provider onboarding](provider-onboarding.md) | Required adapter decisions and conformance fixtures |
| [Platforms](platforms.md) | Internal or host-supplied execution targets and native qualification |
| [Decisions](decisions.md) | Chosen approaches, alternatives and open decisions |
| [Test plan](../testing/aifront.md) | Repeatable headless acceptance and evidence |
| [Windows VM handoff](../testing/windows-vm.md) | Prepared Windows ARM64 sandbox and instructions for its testing agent |

The requirements in these documents describe AI-front. Sections explicitly marked **test app only** are not production requirements. The sample implementation is a reference, not a mandate to use .NET, HTML, HTTP or a particular UI toolkit.

Production includes the screen flow, application logic, provider contract, automatic context and credential boundary. The context editor, fake responses, fault injection, loopback server, development status and test endpoints belong only to the test bed.

The existing game plugins and mods are **legacy experiments**. They may provide evidence or reusable adapters, but are not implementations of this specification. Rebuild those frontends after the core flow and contracts pass acceptance.
