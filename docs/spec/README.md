# AI-front specification

**Version 0.1 — working specification.** Validate and refine this contract through the test app before implementing production frontends. The [product brief](../PRODUCT.md) defines scope and funding constraints.

| Document | Purpose |
| --- | --- |
| [Interaction](interaction.md) | Screens, navigation, waiting, retry and cancellation |
| [Architecture](architecture.md) | Components, host boundaries, state and persistence |
| [Contracts](contracts.md) | Public provider, context and settings interfaces |
| [Decisions](decisions.md) | Chosen approaches, alternatives and open decisions |
| [Test plan](../testing/aifront.md) | Repeatable headless acceptance and evidence |

The requirements in these documents describe AI-front. Sections explicitly marked **test app only** are not production requirements. The sample implementation is a reference, not a mandate to use .NET, HTML, HTTP or a particular UI toolkit.

Production includes the screen flow, application logic, provider contract, automatic context and credential boundary. The context editor, fake responses, fault injection, loopback server, development status and test endpoints belong only to the test bed.

The existing game plugins and mods are **legacy experiments**. They may provide evidence or reusable adapters, but are not implementations of this specification. Rebuild those frontends after the core flow and contracts pass acceptance.
