# Unity Asset Store release

Target: a tested, documented Unity SDK that a developer can publish through the Asset Store. The current companion-based build is **not submission-ready**. This is an acceptance plan, not a claim of Unity approval.

## Architecture decision required

Unity's [submission guidelines](https://assetstore.unity.com/publishing/submission-guidelines), checked 2026-11-08, prohibit executable dependencies, including separately hosted downloads (§1.5.a). The isolated companion is such a dependency. Packaging it or moving it to another website does not resolve that restriction. Source-only export alone also does not establish compliance if the product still requires that executable.

Before release, obtain a written Unity decision on this architecture or implement an accepted replacement. An in-process chat UI would change the promised transcript boundary; a hosted relay would change the no-backend requirement. Neither change is silently assumed. Native OS components and provider-hosted browser experiences need their own feasibility review.

Other submission obligations include disclosed external services/costs and credential handling, third-party notices, accurate platform claims, AI-assisted development disclosure, and validation with Unity's publishing tools. These are tracked below rather than described as completed.

## Release acceptance

| Gate | Required evidence |
| --- | --- |
| Distribution architecture | Written Unity acceptance or a verified replacement meeting product requirements |
| Provider access | Approved distribution mode for every advertised integration; real-account results, not just mocks |
| Package | Reproducible source artifact, sample scene, public API documentation, version/changelog, license decision and third-party notices |
| Functionality | State/configuration, provider switching, streaming/cancel, disconnect, offline/quota and consent tests pass |
| Privacy/security | Credential storage and IPC review; no private data in logs, exports or game-facing responses |
| Platforms | Build and device/browser evidence per claimed platform; unavailable targets clearly reported |
| UX | Keyboard/controller, IME, focus restoration, scaling and screen-reader checks on claimed targets |
| Submission | Owner's publisher account/draft, official validator results, listing media and support details |

Unity's [UPM validation guide](https://docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/asset-store/publishing/upm/validate) describes Publisher Portal registration and the official tool workflow. Its current free-UPM limitation means the owner must choose the distribution route before a paid listing is prepared. Documentation currently differs on size limits; use the stricter 550 MB ceiling until the publishing tool confirms the applicable requirement.

## Ready-to-send architecture question

Recipient: Unity Asset Store publishing support. **Draft only; not sent.**

> We are developing a Unity SDK for player-owned AI chat. Unity supplies game guidance and optional, player-approved state to a local companion. The companion holds provider credentials and renders chat in a browser outside the game process. We operate no hosted backend. We understand §1.5.a prohibits executable dependencies, including separately hosted ones. Is this architecture eligible for any supported Asset Store distribution path or written exception? If not, what constraints apply to source-distributed native components or provider-hosted browser integrations? We will not advertise or submit the companion-dependent SDK as compliant without confirmation.

## Owner-only steps

Live provider login/inference, licensing rights, signing payments, publisher enrollment, external communications and final upload remain owner actions. Development, local builds, offline testing, documentation and packaging continue automatically while those gates are unresolved.
