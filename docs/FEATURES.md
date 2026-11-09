# Features

The intended product is a reusable multi-engine plugin/SDK for independent game developers, starting with Unity and planning for other engines. Players use their own eligible AI accounts or subscriptions. Availability depends on provider access and distribution rights; neither game developers nor the SDK vendor fund player requests. See the [product brief](PRODUCT.md).

## Product capabilities

- Open an in-game chat and choose an available provider and account-supported model.
- Sign in with the player's account, manage the connection, and clear a conversation.
- Automatically attach selected read-only game context. Players do not review JSON or configure sharing; screenshots are not required.
- Stream replies, stop generation, retain unsent drafts, and explain connection or entitlement errors.
- Offer optional account persistence and accessible, localized controls on qualified platforms.
- Use a supported player-owned client or provider connection without an SDK-operated relay or shared billable secret. The current desktop CLI path requires the player's official client. Public non-billable client identifiers may be used.

## Current gaming showcase

The Terraria showcase exercises these features of the reusable desktop SDK:

- A full-width chat panel, focused composer, Enter to send, Escape to close, retained drafts and a scrollable conversation.
- Remembered provider selection, optional setup controls, Stop and Clear.
- Game context captured on open and refreshed before sending: game/version, health, mana, biome, time, gear and progression.
- Context included by default, with failed captures blocking the request instead of using stale state.
- Suggested gaming questions and a spoiler preference. Context is partial; replies should not assume unlisted inventory.
- An animated waiting indicator with elapsed time, Stop, and single-player pause while chat is open.

These UI changes compile but still need in-game acceptance testing. Live desktop-provider tests and the owner's report establish an initial working chat path, not full platform or release qualification.

## Implementation evidence

The [desktop-client transport](research/cli-access.md) is the current priority. Experimental .NET and Java implementations drive [game showcases](showcase/README.md). Separate provider adapters share a session contract; see [provider status](providers/README.md) for their different qualification levels.

Source-only engine integrations provide in-game UI and injectable provider sessions. Earlier engine examples still contain explicit sharing controls; bringing them into line with the automatic player flow remains follow-up work. Offline fixtures are not live account integrations. See [engine status](engines/expansion.md), [provider research](providers/README.md) and [progress](PROGRESS.md).

Voice, screenshots, and write-capable game tools are outside the first release.
