# Historical technical evidence

Archived from the 2026-11-11 handoff; sanitized 2026-11-20 for public source distribution. Private session/account notes, transcripts, machine identifiers and personal setup details are omitted. This is no longer a verbatim operational handoff. Current instructions are in [PROGRESS.md](PROGRESS.md).

Evidence below records past checks at their original revisions. Local logs/screenshots/packages are not included in a fresh clone. Historical commit identifiers are provenance references; a source-only publication may not contain those commits. Neither compilation nor live technical success establishes distribution permission.

## Native rebuild

Unity loads .NET Standard 2.1 Core/CLI libraries in its engine; standard Godot uses native GDScript ports. Neither embeds the test app or requires an AI-front worker. Unity's IL2CPP process boundary uses an in-process native library with the shared process interface.

- Unity source and clean-package EditMode each passed 16 tests; PlayMode and standalone Mono/IL2CPP UI/CLI fixture journeys passed. Native ABI, quoted/non-ASCII paths, pipes/stdin EOF, disposal, descendant cancellation and engine teardown were checked. Two live Codex Sends, one per backend, returned fresh Harbor/checkpoint 2. Package source `1d0ab4d`; package SHA256 `a552fe42d1250fbd5e8af42e3956354cf862595ff3ca67fb3f56604922f986d8`. [Qualification](../engines/unity/QUALIFICATION.md).
- Godot 4.7.2 standard passed clean addon import, native contracts/conformance/process tests, desktop/320px input/layout, release/QA exports and package checks. Atomic setup persistence/rollback passed at `3bb17dc`; mutable-client rollback coverage followed at `981e434`. One exported-player Codex Send returned health 42 after initial capture saw 75. [Evidence](../engines/godot/README.md).
- Windows ARM64 portable/.NET 8 Core, standard-Godot import/contracts/conformance and process/cancellation checks passed at `2c2b9cc`. One headless Godot/Codex Send at `043d1c3` returned fresh health 42. This did not qualify Windows windowed/input or exports. [Evidence](testing/native-windows-evidence.md).

Exactly four rebuild live Sends used synthetic context, with no retries, copied credentials, API-key fallback, other providers or purchases. Later UI/setup changes were checked offline. Direct ChatGPT/Poe native adapters, native OS IME/accessibility/controller behavior, Windows Unity/IL2CPP, Linux, macOS x64 and clean-user distribution remain separate gates.

Package inspection found six managed libraries and one native library in Unity, without an apphost/runtime/executable/log/crash payload. The Godot addon contained 17 production/documentation files without tests/example/runtime. Dependency notices/manifests were included. The offline POSIX runner passed Godot import/three headless suites and two Unity Mono journeys. These are historical package checks, not approval of future artifacts.

## Reference application

### Model catalogs and recovery

Explicit catalogs above five entries gained local case-insensitive search by display name, ID or publisher, with counts, no-results recovery, one Clear action and preserved keyboard/IME focus. Filtering preserves pending choices; reload rejects removed selections. Poe metadata supplies bounded descriptions/publishers. No model names or numerical prices were invented.

Poe offline protocol/metadata tests and the app build passed. Five browser journeys passed at `a1bb01d`; the extended search regression passed at `d5e0ed0`, including five/six-entry transitions, removed choices and provider reset. Desktop/320px layouts were reviewed. Synthetic Chromium composition passed; native OS IME remains unqualified. No live inference or Windows rerun occurred.

Recovery UI checks at `386d3a4` covered credits errors through Settings/account/provider navigation, model selection/cancellation, external links and exact explicit-send counts. Eight focused browser journeys plus Core/build checks passed; desktop/320px layouts were reviewed. Earlier typed errors and guarded native-browser activation passed six focused journeys at `2c81c3a`. These were Mac/offline checks, not a new provider/storage/Windows qualification.

Provider-managed model-choice research distinguishes Poe's website default from explicit external API bot names. Public prompt bots are a documented alternative with unresolved qualification; private bots are excluded. The adapter still uses explicit catalog choices. [Poe dossier](providers/poe.md#provider-managed-model-choice).

### Account setup and reuse

Poe's separate public-client adapter shares protected storage with its auth probe, discovers public model metadata, normalizes Responses output and supports explicit model selection, Stop and typed recovery. A catalog response does not establish account entitlement. Mac Poe/Core/Desktop checks passed; 17 browser cases were covered across a 16/17 run and a focused rerun, not one final full-suite pass. Windows ARM64 at `5f3ae85` passed Poe/Core/Desktop and three browser fixtures. Later fixes at `61ac0fd`/`7f1037b` have focused Mac evidence only. No independently captured successful Poe inference is claimed. [Route limits](providers/poe.md).

Active-provider/saved-account resume preserves chat, draft, retry state and active turns without unnecessary setup. Mac Core and 15 browser journeys plus a two-account layout check passed. Windows ARM64 Core and three focused browser journeys passed at `ca3d38f`; a Mac label-preservation regression passed at `b102347`. [Verification](testing/aifront.md).

Direct ChatGPT setup owns app-specific OAuth credentials, refresh and account-bound sessions independently of Codex. Mac: 24 offline provider scenarios, Core and 14 browser journeys, plus an isolated 16 KiB Keychain round-trip/overwrite/delete. Windows ARM64: 24 provider scenarios and synthetic DPAPI at `989ecd3`, then final Core/account lifecycle and 14 browser journeys at `cba877a`. Provider/storage code was unchanged between checkpoints. Concurrent disconnect/account-switch handling was repaired and regression-checked at `c491b48`. This focused review is not an external security audit. [Direct-route evidence](providers/chatgpt-sign-in.md).

### Earlier Windows CLI baseline

Windows ARM64 .NET Core/content/setup checks passed at `e5fbc7c`, including actual fixture process cancellation. Eleven browser scenarios passed at `f1c5458`; Chromium ran under x64 emulation, with a separate native ARM64 Edge desktop/narrow smoke. Equivalent full/home-relative paths retained Saved status after a UI fix.

Three separately authorized synthetic live queries, one each for Codex, Antigravity and Copilot, succeeded without retries or API-key fallback. This is historical technical evidence, not continuing permission to use accounts. Antigravity was subsequently blocked for release by provider restrictions. See [Windows evidence](testing/windows-vm.md#windows-validation-evidence) and the [Antigravity dossier](providers/antigravity-cli.md).

## Research and architecture

The research pivot produced 35 route-specific dossiers separating entitlement/payer, workload/deployment permission, authentication, runtime, content, privacy/tools, quotas/fallback, dated sources and reopen triggers. Cursor SDK plan funding was resolved as a documentation question; overage, child routing and broader use remain open. Junie 26.11.1 (4020.7) and Cursor CLI 2026.11.10-731fb78 received scoped offline provenance/help checks, not inference or distribution qualification.

Core supplies bounded context/history, cancellation/retry and normalization with readable plain fallback. Failed capture never reuses stale context; opening UI does not send inference. Credentials remain outside frontend state/settings. The test app is evidence infrastructure, while the [blueprint](spec/frontend-blueprint.md), [content contract](spec/content.md), [onboarding gate](spec/provider-onboarding.md) and [platform contract](spec/platforms.md) define portable behavior.

The former archive deferred all engine/store work. That direction was superseded on 2026-11-15 by the [expansion plan](engines/expansion-plan.md). Use the current progress and provider dossiers for decisions.
