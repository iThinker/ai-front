# AI-front specification

**Version 0.2 — working implementation blueprint.** This is the implementation part of the repo's research and guidance collection. Start with the [provider framework](../research/provider-framework.md) and [route catalog](../providers/README.md) to establish access, permission and funding, then apply these contracts. The test app supplies evidence for selected behavior; it is not a universal production qualification. The [product brief](../PRODUCT.md) defines scope.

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
| [Windows VM qualification](../testing/windows-vm.md) | Historical Windows ARM64 evidence and isolated setup instructions |

The requirements in these documents describe AI-front. Sections explicitly marked **test app only** are not production requirements. The sample implementation is a reference, not a mandate to use .NET, HTML, HTTP or a particular UI toolkit.

Production includes the screen flow, application logic, provider contract, automatic context and credential boundary. The context editor, fake responses, fault injection, loopback server, development status and test endpoints belong only to the test bed.

Unity and Godot are active native implementations of this specification; follow the [engine contract](../engines/contract.md) and [end-to-end evidence and limits](../testing/engine-e2e.md). They use their engines' own runtimes and UI, not the test app or a required AI-front worker. [Unreal/Roblox expansion](../engines/expansion.md) and [store preparation](../release/publishing.md) are active investigations; existing Unreal code and other mods remain historical until migrated and qualified. Preparation does not itself authorize marketplace publication or qualify every provider/platform.
