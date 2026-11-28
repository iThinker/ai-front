# Unity Asset Store release

Target: a tested, documented native Unity SDK that developers can obtain through the Asset Store. Unity executes the shared libraries in its own runtime; it does not require an AI-front worker or external .NET runtime. Optional official provider clients remain provider-specific prerequisites. **The CLI-dependent edition is not submission-ready under the published executable-dependency rule.** This is an acceptance plan, not Unity approval. See the [cross-store account checklist](publishing.md) for enrollment preparation.

## Architecture decision required

Unity's [submission guidelines](https://assetstore.unity.com/publishing/submission-guidelines), updated 2026-10-23 and rechecked 2026-11-15, prohibit executable dependencies, including separately hosted downloads (§1.5.a). The current official-client route therefore remains a publishing blocker unless Unity confirms an applicable exception or the architecture changes. Player-installed executables and source-only packaging do not establish an exemption. This is a reading of the published rule, not a package-specific rejection.

Reuse the CLI edition's [native Mono/IL2CPP and clean-import evidence](../../engines/unity/QUALIFICATION.md); it does not establish provider or store distribution permission. Repository/download distribution remains a separate candidate subject to licensing and provider conditions. For an Asset Store edition, qualify an in-process user-funded provider connection or OS framework, or obtain an applicable exception/change to the rule. No qualifying connection or exception is established. An OS model would be a disclosed local-provider option, not access to an existing cloud subscription. Describe transcript isolation accurately; a hosted relay remains outside scope.

The [Copilot SDK's experimental in-process runtime](../providers/copilot-cli.md) is now a concrete candidate: native execution without a CLI child, a .NET Standard 2.0 binding and documented user-owned Free-tier usage. This removes one architectural mismatch in principle; Unity/native packaging, account/funding boundaries and submission eligibility are still unverified.

Other submission obligations include disclosed external services/costs and credential handling, third-party notices, accurate platform claims, AI-assisted development disclosure, and validation with Unity's publishing tools. These are tracked below rather than described as completed.

## Release acceptance

| Gate | Required evidence |
| --- | --- |
| Distribution architecture | In-game integration meeting the executable-dependency rule, documented privacy boundary and provider permission; normal Unity submission review |
| Provider access | Approved distribution mode for every advertised integration; real-account results, not just mocks |
| Package | Reproducible source artifact, sample scene, public API documentation, version/changelog, [MIT license](../../LICENSE) and third-party notices |
| SDK terms | Code under the Asset Store EULA or Unity-approved terms; obtain the written review required for alternative/additional subscription SDK terms (§1.2.c) |
| Functionality | First-use setup, saved-provider resume, provider switching/rollback, fresh bounded context, capture failure without stale reuse, normalization/plain fallback, cancellation and explicit screen-local retry |
| Privacy/security | Credential storage and process boundary review; credentials/private diagnostics absent from logs, exports and host-facing results; no claim that the embedding host cannot inspect its own memory |
| AI data use | Disclosed necessary data access; no external/general-model training without explicit developer consent; no unreasonable editor interference (§1.1.j–l). Review provider controls; this is not a player JSON-review gate. |
| Platforms | Build and device/browser evidence per claimed platform; unavailable targets clearly reported |
| Render pipeline | For submissions using Unity 6.5+, demonstrate URP or HDRP support (§1.3.c); existing macOS results alone do not record this release check |
| UX | Keyboard/controller, IME, focus restoration, scaling and screen-reader checks on claimed targets |
| Submission | Owner's publisher account/draft, official validator results, listing media and support details |

Unity's [UPM validation guide](https://docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/asset-store/publishing/upm/validate) describes the official tool workflow. Select the package format and free/paid route before validating the exact candidate. Prepare accurate dependencies/service terms/costs, credential handling, notices, supported-platform claims and AI-use disclosure according to the submission guidelines. No current store-validator or draft evidence is claimed.

## Authorization and remaining owner steps

Publisher enrollment/agreements, licensing decisions, signing/payment arrangements, external communications and submission/publication require explicit owner action. Use offline fixtures by default. Live requests require authorization for the current task and provider/account; historical tests do not grant continuing access. Honor existing task-scoped authorization, use no API-key fallback and do not repeat successful calls to refresh documentation. Local development, offline checks, documentation and package preparation continue within the agreed scope. No JSON review or sharing gate is required.
