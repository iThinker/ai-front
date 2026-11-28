# Native engine expansion and publishing preparation

Started 2026-11-15 at the owner's request. This work supersedes the blanket deferral of other engine investigations and store preparation in the previous handoff; it does not authorize publication, account agreements, purchases or a different inference payer.

## Intended outcome and acceptance

Confirm the delivered Unity/Godot scope, attempt the next decision-changing Unreal and Roblox work, recommend further engine targets, and give the owner a current account/enrollment checklist for the appropriate stores.

- Inspect existing implementations and available native toolchains before choosing a port. Distinguish source, offline, native, live-account and distribution evidence.
- For Unreal, compare extending the existing C++/UMG binding with a native rewrite or shared core. Prove the highest-risk available boundary before expanding implementation; give a reproducible native qualification step if the engine is absent.
- For Roblox, separately assess published experiences and Studio plugins. Establish a documented player-entitlement transport and account return before building an adapter. Preserve a concrete blocker/reopen trigger if none qualifies.
- Ground publishing accounts, technical eligibility and store restrictions in dated primary sources. Enrollment is separate from provider distribution permission.
- Recommend additional engines by deployment fit and distribution route, without claiming an unsupported popularity ranking.

## Contracts, target and dependencies

The [product](../PRODUCT.md), [frontend blueprint](../spec/frontend-blueprint.md), [native contract](contract.md), [provider framework](../research/provider-framework.md) and [workflow review](../agent-workflow-review.md) govern this work. Preserve native UI/runtime, personal entitlement, automatic bounded read-only context fresh per attempt, normalization/plain fallback, explicit retry, cancellation and owner work. First-use setup, progress, screen-local recovery, keyboard access and preserved drafts are required for any new frontend; development fixtures remain outside its product pane.

Initial Unreal target: desktop macOS ARM64, with other targets independently qualified. Roblox target: published player experiences first; creator-side Studio functionality is a separate product. Dependencies to establish are engine/editor availability, approved provider routes, account/platform policy and store packaging rules. Existing Unity/Godot evidence may be reused only within its recorded scope. Use offline fixtures; no new live call is necessary for this research.

## Work ownership

Main owns product/deployment decisions, additional-engine comparison and final evidence review. Separate agents investigate Unreal, Roblox and store accounts with narrow file ownership. A separate review checks high-risk conclusions against sources and the final diff. Existing uncommitted guidance changes are preserved.

## Results

The investigation and local publishing preparation are complete; a new Unreal/Roblox player plugin is **not** delivered.

- [Unreal](unreal.md): retain the useful module/session seam and port controller/UI natively after a first real build/import. Loading C# or a separate worker adds unsupported deployment machinery; a shared C++ rewrite adds unnecessary work across delivered engines. No Unreal installation was found. The [macOS runner](../../engines/unreal/preflight-macos.sh) now checks an explicit engine root and invokes BuildPlugin into fresh output. No legacy C++ policy changed.
- [Roblox](roblox.md): direct player CLI access is blocked for the assessed runtime; no complete alternative player-entitlement/account/moderation route was established. Studio creator tooling and Roblox-served AI do not satisfy the existing product. Documentation evidence, not a misleading fixture adapter, resolves the immediate implementation decision.
- [Additional engines](expansion.md): GameMaker and RPG Maker MZ are the next suggested investigations, with Defold, Cocos Creator, Construct and GDevelop qualified by export/runtime constraints.
- [Publishing](../release/publishing.md): dated owner account/enrollment instructions and release gates cover Unity, Godot's new store, Fab and Roblox. [Listing drafts](../release/listing-draft.md) now describe the native Unity/Godot implementations and their actual evidence instead of the historical companion.

An independent agent reviewed the raw changes and decisive primary sources. Main sampled those sources and independently ran shell syntax/help, missing-engine failure and disposable synthetic wrapper checks: no output on check-only, preservation of existing output, rejection of output under the engine, exact spaced arguments, and propagation of failed-UAT exit/output. This establishes wrapper behavior only; no Unreal compiler/editor/player, Roblox runtime or store onboarding ran. Relative-link and whitespace checks cover the changed documentation. Prior Unity/Godot evidence was reused; no new live request, install, account agreement, purchase or publication occurred.

Remaining: owner-controlled Epic/Unreal installation with a compatible Xcode/SDK, then native import/build and the current frontend port; one qualifying Roblox player route before adapter work; publisher/free-paid choices and provider/store eligibility before submission. The owner selected [MIT](../../LICENSE) on 2026-11-27, resolving the project license choice. This investigation used baseline `16a5926`; current completion status is in [progress](../PROGRESS.md). This task exercised narrow delegation and source/claim review; it did not evaluate model quality or native implementation performance.
