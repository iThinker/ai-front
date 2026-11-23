# Unreal native candidate

Reviewed 2026-11-15. Unreal is a desktop native-port candidate under the [expansion plan](expansion-plan.md). The [existing C++/UMG runtime plugin](../../engines/unreal/GameChat/) is a **legacy source experiment**, not a current AI-front frontend. Its previous consent/schema-review instructions are superseded by the [engine contract](contract.md). No Unreal build, UHT, native UI, packaged-player or live-provider result has been established here.

## Decision and missing contracts

Preserve the runtime module and injected `UGameChatSession` request/event seam, then port the portable controller behavior to native C++ and UMG after the first engine build. Native engine UI/runtime fits the deployment boundary without an AI-front executable or additional managed runtime.

| Approach | Decision |
| --- | --- |
| Extend the legacy UI unchanged | Rejected: consent, scope review and optional context conflict with automatic fresh context. Its small module/session seam can still be reused. |
| Native C++ controller and UMG port | Preferred next implementation: one controller owns state and attempts; native views consume normalized plain fallback. First establish the engine/build boundary before expanding source. |
| Load the shared C# core | No qualified CLR/AOT bridge exists here. Adding a runtime or worker would conflict with deployment constraints; Unity's engine-managed C# availability does not transfer to Unreal. |
| Introduce a shared C++ core for all engines | Possible later, but would add interop and packaging work to already qualified Unity/Godot references before proving this target. Share semantic fixtures first. |

Source inspection found these material gaps; the current source is deliberately unchanged:

- `GameChatWidget` exposes Share/Review and schema consent. `OnSend` captures only when consent is checked and permits a message without context. The new controller must capture automatically on open and each Send/Retry, abort on capture failure, and never reuse stale state.
- Its JSON helper accepts arrays and relies on the JSON parser's duplicate-key interpretation. Current context must be an unambiguous bounded object, with shared UTF-8/depth limits.
- There is no Providers/Setup/Settings flow, nonsecret saved-provider resume, model selection, screen-local setup/retry recovery or qualified real provider adapter. `GameChatOfflineSession` produces a deterministic local sentence; its `ready` string is not authentication evidence.
- There is no common normalized-content/plain-fallback pipeline or bounded completed model history. Existing incremental transcript append, output cap, request IDs and timeout are useful starting points, not full content/lifecycle acceptance.
- Keyboard Enter/Shift+Enter, focus return, narrow/desktop scrolling, progress, preserved drafts across navigation, cancellation and teardown require actual native journeys. An injected provider must deliver game-thread events; unrelated provider processes must remain untouched.

The smallest subsequent implementation is an offline-spied attempt/controller slice proving fresh capture, failure without send, exact request counts and ignored late callbacks. A complete frontend or provider port should follow successful native compilation/import, rather than accumulate uncompiled policy code. Provider permission and user funding remain governed by the [provider framework](../research/provider-framework.md); no available engine API establishes distribution rights.

## Observed local preflight

The 2026-11-15 preflight used macOS 27.2 (`26B123`), ARM64 and Xcode 27.2 (`27B52`). `xcrun` located clang, Metal and the macOS SDK. No Unreal Editor or UnrealBuildTool installation was available in the checked environment, so no native build was attempted.

The [macOS preflight runner](../../engines/unreal/preflight-macos.sh) requires an explicit engine root. Shell syntax/help checks passed; checking the absent `/Users/Shared/Epic Games/UE_5.7` failed with exit 2 before creating output or invoking UAT. The example version is a missing-path probe, **not** a recommended engine version. No engine was installed, owner account opened, agreement accepted, project modified or inference sent.

A disposable synthetic engine/RunUAT fixture also verified wrapper behavior: check-only creates nothing, existing output/sentinel is preserved, output beneath engine/plugin source is rejected, paths with spaces reach the exact four intended UAT arguments, and exit 17 preserves failed output and propagates that exit status. This is shell-wrapper evidence only; the synthetic runner did not compile Unreal source. Temporary fixtures were removed. Whitespace and local Markdown link checks passed.

The riskiest immediate dependency is a pinned installed Unreal version compatible with the selected Xcode/SDK. Epic's versioned 5.7 [macOS requirements page](https://dev.epicgames.com/documentation/en-us/unreal-engine/macos-development-requirements-for-unreal-engine?application_version=5.7), reviewed 2026-11-15, still has a version-history table ending at 5.6 and does not establish Xcode 27.2 compatibility. Do not infer support merely because a toolchain exceeds a documented minimum.

## Reproducible build and import

The next owner action is to use their Epic account and official [installation flow](https://dev.epicgames.com/documentation/en-us/unreal-engine/install-unreal-engine), choose a stable macOS engine release with a verified Xcode/SDK range, and complete any account/license prompts themselves. An existing Epic account can be used; publisher enrollment and provider login are not needed for this offline compile. Do not change global Xcode selection or accept agreements silently. Once installed, provide its actual root rather than the example below.

From the repository root:

```sh
bash engines/unreal/preflight-macos.sh --help
bash engines/unreal/preflight-macos.sh --engine "/absolute/path/to/UE_ROOT" --check
```

`--check` checks presence only and never builds or creates output. For a compile/package attempt, choose an existing writable parent and a **new**, unused output path outside the engine and plugin source:

```sh
bash engines/unreal/preflight-macos.sh \
  --engine "/absolute/path/to/UE_ROOT" \
  --output "/absolute/existing/qa-parent/GameChat-first-Mac"
```

The runner invokes that engine's `Engine/Build/BatchFiles/RunUAT.sh BuildPlugin` with the plugin descriptor, fresh package path and `-TargetPlatforms=Mac`. It rejects existing output, reserves only its new output and preserves failed output for diagnosis. UAT may create normal engine-tool logs/cache; the wrapper does not select an engine, modify engine settings or use an owner project. Engine-bundled build tooling is distinct from a shipped AI-front runtime dependency. Retain the full command/exit status, engine `Build.version`, Xcode/SDK versions and compiler log. Verify installed `BuildPlugin -Help` and resulting architecture slices before claiming version/architecture coverage. **Success establishes compilation/package generation only.**

Then use a new disposable blank **C++** project for the same engine. Copy the generated package into its `Plugins/GameChat` directory (never overwrite an existing plugin), enable it and build/load the Editor target. Epic documents project plugin discovery and runtime modules in [Plugins](https://dev.epicgames.com/documentation/en-us/unreal-engine/plugins-in-unreal-engine?application_version=5.7). UMG is the native presentation mechanism; see Epic's [UMG quick start](https://dev.epicgames.com/documentation/en-us/unreal-engine/umg-ui-designer-quick-start-guide-in-unreal-engine).

The legacy `GameChat.Context.UpdatePolicy` automation case is a source-level bounds/schema check, not current product acceptance. Run it in that disposable project through Tools > Test Automation, or adapt the following to the pinned engine executable and new report directory, following Epic's [automation instructions](https://dev.epicgames.com/documentation/en-us/unreal-engine/run-automation-tests-in-unreal-engine):

```sh
"/absolute/path/to/UE_ROOT/Engine/Binaries/Mac/UnrealEditor.app/Contents/MacOS/UnrealEditor" \
  "/absolute/path/to/disposable/AIFrontProbe.uproject" \
  '-ExecCmds=Automation RunTest GameChat.Context.UpdatePolicy;Quit' \
  '-ReportExportPath=/absolute/existing/qa-parent/GameChat-first-report'
```

Inspect the report and confirm the named test actually ran; a clean process exit or an empty test list is insufficient. These commands are prepared instructions, not commands executed against Unreal in this environment.

After the native port, qualify complete first-use/setup/chat/settings, desktop and 320px layouts, keyboard/draft/error/retry/cancel/close journeys and exact provider counts with offline fixtures. Export a Mac player and import the plugin into another clean project; verify native behavior, dependencies and process cleanup there. Compile/package, editor automation, UI journeys, live-account checks and distribution permission remain separate evidence layers. Do not run a live request merely to unblock compilation.

## Primary evidence and limits

All sources above were reviewed 2026-11-15; docs without effective dates are described by retrieval date. Epic's [Automation Tool overview](https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-automation-tool-overview-for-unreal-engine) establishes the UAT role. The older official [Marketplace guidelines, section 2.6.3](https://www.unrealengine.com/en-US/marketplace-guidelines) show the `RunUAT BuildPlugin -Plugin -Package` command; their legacy Marketplace wording is **not** current Fab enrollment guidance. Exact installed command help and a successful local run remain necessary because this environment has no Unreal toolchain. The inaccessible BuildPlugin API page supplied no evidence. No new Unreal source policy, live adapter, published package or store approval is claimed.
