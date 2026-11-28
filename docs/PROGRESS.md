# AI-front progress and handoff

Updated 2026-11-27. Start with [PRODUCT.md](PRODUCT.md), the [provider framework](research/provider-framework.md), [route catalog](providers/README.md) and [blueprint](spec/README.md). Research and portable guidance are primary; Unity/Godot are active native references. Unreal/Roblox implementation and release gates remain below. The [sanitized archive](PROGRESS-ARCHIVE.md) records earlier technical evidence, not current operating instructions.

## Pending-work completion

### Native direct ChatGPT delivered

Unity and standard Godot now prefer direct ChatGPT for new configured macOS setups, preserve existing CLI connections and need no provider executable for this route. Unity embeds compatible managed libraries; Godot uses GDScript plus an in-process Keychain bridge. Both use the host's truthful app name and credential namespace. [Protocol/permission assessment](providers/chatgpt-sign-in.md#native-plugin-implementation) and [architecture decision](spec/decisions.md). This supersedes the earlier CLI-only native status and recommendation to defer direct implementation.

At baseline `f835999` plus this working candidate: 54 shared offline ChatGPT cases and Core/CLI checks pass. [Unity](../engines/unity/QUALIFICATION.md) clean import/EditMode/PlayMode and exported Mono/IL2CPP direct journeys passed; [Godot](../engines/godot/README.md) native protocol/HTTP/teardown, actual Keychain, clean addon import and exported desktop/320px journeys passed. Main sampled source changes, logs and full Settings/error/account screens. Native packages and source hashes are retained in ignored local manifests. Final shared scope-parsing changes are separately fixture-verified and restaged; full native suites were not repeated for those platform-independent changes. Zero live provider requests or real account reads occurred.

Independent review and native runs resolved lost refresh rotation on cancellation, aged pending identity, explicit scope removal/reconsent, Godot failed-write/scene-teardown races, streamed output and native keyboard/layout faults. Native storage exposed as an editor class triggered fresh Godot import crashes; keeping this internal backend unexposed fixed that boundary. Per owner request, all macOS Godot QA now uses the [quiet runner](../scripts/godot-test/README.md): a verified fatal-signal guard logs nonzero failures without unexpected-quit dialogs. Original engines/system crash settings are unchanged. No live entitlement, non-macOS direct route or distribution qualification is implied; current manuals identify those checks.

### Earlier Sign in with ChatGPT DevKit assessment

This records the preceding research task; the delivered implementation above supersedes its native status and deferred fixes.

Compared official DevKit `0a36fef` with our direct adapter and current documentation: **same OAuth/Responses route**, separate from Codex CLI. [Assessment and native recommendation](providers/chatgpt-sign-in.md#official-devkit-comparison--2026-11-22). Its noncommercial source license restricts anticipated commercial development/testing; API service eligibility is separate. Recommend independently implemented native providers for eligible hosts, without Node/Electron or an extra AI-front runtime. No provider implementation changed.

At repository `f835999`, macOS ARM64 sample build (SDK 8.0.318, zero warnings/errors), 24 offline protocol cases and three account browser journeys passed. Desktop/390px/320px screens were sampled; keyboard access and preserved drafts exercised. Independent review identified refresh cancellation/persistence, refreshed identity/timing and structured-error gaps to reproduce before porting. Existing tests do not cover those gaps. Zero real credential reads/live requests; upstream inspected but not installed/run. Native direct ChatGPT and live terminal success remain unqualified. No distribution approval is implied.

Reviewed and completed the guidance audit, engine/store investigation and source-privacy/tooling changes accumulated after `16a5926`. The checkout move exposed existing content edits (57 tracked files and six new files), not Git permission or line-ending noise. Ignored Python environments retained the former location; generated launchers, activation and editable-install paths were repaired with local backups. Activation, console tools and companion imports now resolve from the relocated checkout.

Independent review found and resolved a native QA regression where explicit `./client` could select a different PATH executable, obsolete inherited live-account authorization and unsupported guidance-validation wording. [Tooling regressions](../tests/tooling/test_native_paths.py) cover both engine options, including missing explicit paths; the shared offline verification task runs them. [Development guidance](DEVELOPMENT.md) now covers relocation.

Validation on macOS ARM64: app build with an explicit .NET 8 SDK override (zero warnings/errors), Core/CLI offline checks, 33 synthetic portability checks, 52 companion tests, three native-path tests covering six CLI cases, and two offline browser setup/recovery journeys passed. One additional MCP test requires Python 3.11+ and was skipped. All 120 Markdown files passed local-link checks; the 460-file source snapshot passed the redacted secret scan with no findings. Unreal wrapper syntax/help and missing-engine failure were checked; existing native qualification was not repeated. No new engine installation, provider request, account change, publication or history rewrite occurred. Licensing, native target and store/provider permission gates remain separate.

## Public repository preparation

Source privacy cleanup and verification are complete within the [release-readiness scope](release/public-readiness.md). Personal account/session notes and machine identifiers have been removed from public guidance. Private originals remain in ignored local storage. Scripts use installed tools or explicit overrides; offline fixtures remain the default. The optional source-only ZIP in ignored `.local/public-release/` is the 2026-11-20 snapshot, with checksum/manifest and no Git history or private local data identified by that audit. Regenerate and verify it before publishing a later revision.

**No security-critical secret exposure was identified in the scanned history.** Remaining email/path, local VM/session and account/workflow notes are nonsecret privacy disclosures. The owner accepts email and local-path disclosure; the audit does not require rewriting history. This supersedes the earlier blanket publication warning. The source-only ZIP remains optional. No publication or history rewrite occurred during that audit.

The owner selected the [MIT License](../LICENSE) on 2026-11-27 for original project code and documentation, superseding the unresolved license choice. README and release guidance now reflect it; third-party licenses and provider/store permissions remain separate. Verification covers license text, changed documentation links and whitespace; no runtime or native qualification was repeated.

Validation: source/privacy and Git-history scans, independent review, 33 synthetic tooling checks, app build and Core/CLI offline checks passed within the [reported scope](release/public-readiness.md). Historical privacy findings are distinguished from credential risks; remote hosted surfaces were not audited. Native/runtime qualification below was reused, not repeated.

## Delivered and qualification limits

- **Unity, macOS ARM64:** native Mono/IL2CPP UI and CLI fixture journeys, clean package import, EditMode/PlayMode and process/lifecycle checks passed. Source and clean-import EditMode each passed 16 tests. One live Codex Send per backend returned fresh synthetic context. Package source: `1d0ab4d`. [Qualification](../engines/unity/QUALIFICATION.md).
- **Godot 4.7.2 standard, macOS ARM64:** clean addon import, contracts/conformance/process checks, desktop/320px input/layout and release/QA exports passed. Setup rollback received focused offline checks at `3bb17dc`/`981e434`; production package source is `3bb17dc`. One exported-player Codex Send returned fresh synthetic context. [Evidence](../engines/godot/README.md).
- **Windows ARM64:** portable/.NET 8 Core and standard-Godot import/contracts/conformance/process checks passed at `2c2b9cc`. One headless native Godot/Codex Send at `043d1c3` returned fresh synthetic context. Windowed/input and exported-player qualification remain open. [Evidence](testing/native-windows-evidence.md).

The rebuild used exactly four live Codex Sends with synthetic context and no retries or API-key fallback. Later UI/setup fixes were checked offline. These results do not establish provider distribution rights or complete tool isolation. Native Windows Unity/IL2CPP, Linux, Windows x64, macOS x64, mobile/Web/consoles, real OS IME/accessibility/controller behavior and clean-user distribution remain unqualified. See [engine acceptance](testing/engine-e2e.md).

The reference app implements shared normalization/plain fallback, automatic fresh bounded context, protected direct-account storage, saved-account/provider resume, inline recovery/external links and searchable model catalogs. Earlier Mac search evidence is `a1bb01d`/`d5e0ed0`; it does not extend Windows qualification. Direct ChatGPT now also has the native macOS implementation above; Poe remains reference-app-only. See [verification](testing/aifront.md) and the [archive](PROGRESS-ARCHIVE.md) for earlier scoped evidence. Raw local artifacts are not shipped; reproduce checks against any release candidate.

## Next work

1. **Release:** include the [MIT license](../LICENSE) and third-party notices in release packages, and review the [publication boundary](release/public-readiness.md), including unaudited hosted surfaces. History cleanup is optional for the identified nonsecret disclosures. Provider/store distribution gates remain separate.
2. **Unreal:** obtain a compatible editor/toolchain, run the [preflight](../engines/unreal/preflight-macos.sh), then establish clean build/import before native controller/UMG migration. Existing legacy consent UI is not blueprint-compliant. [Decision](engines/unreal.md).
3. **Roblox:** the player-local CLI route is blocked; server HTTP and creator-side Studio access do not establish player entitlement. Reopen only on a complete permitted player route or an explicit creator-tool scope change. [Assessment](engines/roblox.md).
4. **Native follow-ups:** qualify one intended host's real ChatGPT consent/completed reply with current-task authorization, then other platforms and clean-user installation. Unity now uses replacement rather than delete-before-move; fault-injected replacement preservation remains worth checking. Godot's base setup-signal arity is repaired. Shared journey data remains an incomplete parity oracle. [Review](agent-workflow-review.md).
5. **Research:** establish intended hosts' service/distribution eligibility. Resolve Cursor overage/routing/isolation and general-host permission; Junie agreement/cached-account ACP/tool retention; Poe downstream terms; Muse/Mistral workload, privacy and billing gates. Follow [PLAN.md](PLAN.md) and the dated dossiers before installs or adapter work.

[Publishing guidance](release/publishing.md) separates account setup, license decisions, store eligibility and provider rights. Unity executable dependencies and Fab standalone-value requirements remain gates; Godot's current store beta is free-only. Further engine investigations are ranked by fit in the [expansion plan](engines/expansion.md). Outreach, purchases, new unapproved live requests and marketplace publication remain deferred.

## Safe continuation

Use isolated settings and synthetic context. Preserve existing local sessions, accounts, credentials and drafts; their details belong in private local handoffs, not this file. Repository documentation grants no account access. Honor explicit authorization in the current task, without assuming it transfers to another contributor or environment.

Use .NET 8 on PATH or `AIFRONT_DOTNET` for the reference app. Native Unity/Godot do not require an extra AI-front executable or .NET installation. Explicit tool paths and platform instructions are in [development](DEVELOPMENT.md) and [engine testing](testing/engine-e2e.md).
