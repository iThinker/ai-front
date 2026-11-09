# Features

The intended product is a source-only Unity plugin that lets players use their own eligible AI accounts or subscriptions. Availability depends on provider access and distribution rights; the game developer does not fund requests or supply an API key.

## Product capabilities

- Open an in-game chat and choose an available provider and account-supported model.
- Sign in with the player's account, manage the connection, and clear a conversation.
- Let the game supply guidance and a read-only context snapshot when chat opens. Show players what will be shared and let them control sharing.
- Stream replies, stop generation, retain unsent drafts, and explain connection or entitlement errors.
- Offer optional account persistence and accessible, localized controls on qualified platforms.
- Run without a required companion executable, separate dependency download, project backend, or developer-funded AI service.

## Prototype evidence

The current implementation is a research prototype with a separate local companion. It demonstrates a subset of these capabilities using offline fixtures; it is not the intended release architecture. Account, provider rights, platform, and distribution qualification remain open. See [provider research](providers/README.md), [test evidence](testing/README.md), and [progress](PROGRESS.md) for actual support and remaining work.

Voice, screenshots, and write-capable game tools are outside the first release.
