# Native engine end-to-end qualification

Started 2026-11-11. This is the acceptance plan for rebuilding Unity and standard Godot from the [AI-front blueprint](../spec/README.md). Results must name the exact engine, OS/CPU, build revision, provider route and whether the run used fixtures or a real account. A build or reference web-app pass alone does not qualify a plugin.

## Architecture under test

Unity runs compatible Core/provider libraries inside Unity; Godot runs its GDScript presenter and provider ports. UI is native in both engines. There is no browser test-app embed or required AI-front worker/.NET runtime. Optional official provider CLIs retain their own installation and account prerequisites. The initial real execution route is the existing Codex ChatGPT login; additional native account/CLI routes require their own evidence.

The test examples provide synthetic host state and injectable offline providers. Fixtures exercise account setup and model selection without credentials, inference or a development pane inside chat. Runtime errors, latency and malformed output are test inputs, not production features.

## Acceptance matrix

| Layer | Required journey / observation | Evidence |
| --- | --- | --- |
| Shared/native contract | Context bounds, safe normalization, one terminal event, late-event rejection, explicit retry and completed-history rules | Focused headless tests using the same libraries/ports the engine loads |
| Engine UI | Open → provider selection → setup → chat; send with fresh context; stream/wait; Stop/error/retry; Settings/Back; same-provider resume; close/reopen | Real engine scene, actual native UI events and exact provider-request counts |
| Model selection | Five/six search boundary, name/ID/publisher filtering, details/empty/reload, no autosend, preserved selection/draft | Native fixture journey; optional capability only for routes with model metadata |
| Lifecycle | Main-thread capture, scene destruction, engine quit, provider switch and interrupted client | Owned process/subscription cleanup; no stale context or orphaned attempt |
| Input/layout | Composer focus, Enter/Shift+Enter/Escape, reading history, long model/account labels, complete error and Settings screens | Desktop and narrow screenshots; actual keyboard/pointer checks in a running player |
| Packaging | Import in a clean example; build/export; launch outside the editor; missing-provider recovery | Artifact contains required libraries/addon files and notices; no dependency on repository paths, .NET SDK or an AI-front service |
| Real provider | One short synthetic-context question per engine using existing Codex login | Native UI → official CLI → completed normalized reply identifying the engine/context; no API-key fallback |
| Wider platforms | Repeat process, browser, storage and player checks on each advertised OS/backend/architecture | Native target evidence; emulation and unsupported routes labeled explicitly |

Use isolated nonsecret settings and synthetic data. Never copy authentication files into a test profile, reset the owner's reference-app session or send a live request merely by opening UI. The standing Codex authorization covers focused tests with the existing login. Other live providers, purchases and distribution decisions still need owner action.

## Test execution and artifacts

Each engine README will identify its committed native runner and packaging command. Keep results/screenshots under ignored `.local/test-results/`, with a concise checked-in summary pointing to commands and revisions. Re-run changed layers and relevant regressions; do not repeat every provider suite for a view-only change.

Initial native targets are macOS ARM64 with Unity 6000.6.8f1 and Godot 4.7.2. The existing Windows ARM64 VM can qualify exported players and installed clients independently; it does not stand in for Windows x64. Linux, mobile, Web and consoles remain unqualified until their native execution route is established. Engine support for a target does not imply that a desktop CLI or credential store works there.

Manual qualification remains necessary for real OS IMEs, screen readers, controller/touch conventions, clean-user installation, signing/notarization and approved distribution. Automation should prepare exact steps and artifacts, not label those cases passed from screenshots or compilation.
