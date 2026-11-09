# Unity Asset Store release

Target: a tested, documented Unity SDK that developers can obtain through the Asset Store. The current product priority is in-game chat through a player-installed official CLI. The historical SDK-operated companion is not required. **The CLI-dependent edition is not submission-ready under the published executable-dependency rule.** This is an acceptance plan, not a claim of Unity approval; the reusable SDK can have other distribution channels.

## Architecture decision required

Unity's [submission guidelines](https://assetstore.unity.com/publishing/submission-guidelines), checked 2026-11-08, prohibit executable dependencies, including separately hosted downloads (§1.5.a). This affects the prioritized player-installed CLI mode as well as the historical companion. Packaging an executable separately, making it player-installed or exporting only source does not establish eligibility.

Continue the CLI edition's runtime proof and prepare developer distribution through the repository/downloads, subject to licensing and provider conditions. For an Asset Store edition, qualify an in-process player-funded provider connection or OS framework, or obtain an explicit applicable exception/change to the rule. No such qualifying connection or exception is established yet. An OS model would be a separately disclosed local-provider option, not access to an existing cloud subscription. Transcript isolation must be described accurately. A hosted relay remains outside scope.

The [Copilot SDK's experimental in-process runtime](../providers/copilot-cli.md) is now a concrete candidate: native execution without a CLI child, a .NET Standard 2.0 binding and documented user-owned Free-tier usage. This removes one architectural mismatch in principle; Unity/native packaging, account/funding boundaries and submission eligibility are still unverified.

Other submission obligations include disclosed external services/costs and credential handling, third-party notices, accurate platform claims, AI-assisted development disclosure, and validation with Unity's publishing tools. These are tracked below rather than described as completed.

## Release acceptance

| Gate | Required evidence |
| --- | --- |
| Distribution architecture | In-game integration meeting the executable-dependency rule, documented privacy boundary and provider permission; normal Unity submission review |
| Provider access | Approved distribution mode for every advertised integration; real-account results, not just mocks |
| Package | Reproducible source artifact, sample scene, public API documentation, version/changelog, license decision and third-party notices |
| Functionality | State/configuration, provider switching, streaming/cancel, disconnect, offline/quota and consent tests pass |
| Privacy/security | Credential storage and IPC review; no private data in logs, exports or game-facing responses |
| Platforms | Build and device/browser evidence per claimed platform; unavailable targets clearly reported |
| UX | Keyboard/controller, IME, focus restoration, scaling and screen-reader checks on claimed targets |
| Submission | Owner's publisher account/draft, official validator results, listing media and support details |

Unity's [UPM validation guide](https://docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/asset-store/publishing/upm/validate) describes Publisher Portal registration and the official tool workflow. Confirm the applicable free/paid route before preparing a listing. The current submission guidelines specify 6 GB for submissions and 700 MB for UPM offerings; the source SDK is far below either limit.

## Owner-only steps

Live provider login/inference, licensing rights, signing payments, publisher enrollment, external communications and final upload remain owner actions. Development, local builds, offline testing, documentation and packaging continue automatically while those gates are unresolved.
