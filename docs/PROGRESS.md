# Progress and handoff

Updated 2026-11-08. Read [PRODUCT.md](PRODUCT.md) first. This remains a reusable multi-engine SDK with in-game chat, player-owned entitlement, automatic bounded game context and no vendor/developer inference billing. The owner explicitly removed player-facing JSON reviews and sharing approvals; do not reintroduce them. Desktop clients and showcases are current; outreach is deferred.

## Current result

The owner reports that Codex chat worked in Terraria. The latest staged mod simplifies that flow: automatic context, full available width, visible waiting feedback and single-player pause. Latest in-world/UI acceptance remains open.

- Primary choices: Codex, Antigravity, Copilot. Claude and the fixture are under Settings. Provider/path choices persist; selection and reopening never send an AI request automatically.
- Enter sends; Escape closes; drafts survive closing. The installed Enter handler ignores WritingText, so the mod claims CurrentInputTextTakerOverride in PostUpdateInput and releases only its own claim. A reversible hook extends vanilla CanPauseGame while single-player chat is open, without changing player preferences or unpausing other menus.
- The panel uses available window width; its old 760-unit cap is removed. Font-measured wrapping uses exponential/binary fit. A timed animated Thinking indicator remains until completion, Stop or error; Send is disabled while busy. Scrollback, quick gaming questions and spoiler preference remain.
- Context is captured on open and refreshed before every send: game/version, health/mana, biome/depth, daytime/difficulty, held item, hotbar/equipment and progression. Failed/invalid captures block sends rather than using stale state. There are no Share/View JSON controls or stored approval fingerprints. No player/world names, seed, chat or screenshots are captured.
- The shared controller exposes automaticContext mode, used by Terraria. Older engine examples and manual-consent APIs remain for compatibility and still need player-flow alignment; they are not the intended default UX.

## Evidence

| Component | Verified | Remaining |
| --- | --- | --- |
| Codex .NET adapter | CLI 0.163.0, reported ChatGPT login; five authorized synthetic live requests for text, JSON, history, refreshed state, restored consent and relevant Terraria advice | Latest in-game UX, live cancellation, provider-side funding accounting, effective managed tool/hooks isolation, other OSes |
| Antigravity .NET adapter | CLI 1.5.3; fixed real help-on-stderr failure; prompt-free preflight passes using tModLoader .NET 8 ARM64 host; offline protocol/process regressions pass | Actual account/inference, inherited hooks and funding |
| Copilot .NET adapter | Official CLI 1.0.107; capability check; offline stdin/context/history, stripped environment, empty provider registry, cancellation and pipe-pressure fixtures | Actual account/inference, provider-managed retention and effective tool filtering |
| Shared controller | Core suite and automatic-context lifecycle/legacy-consent suites pass; .NET 6/8 builds pass | Further host/runtime qualification |
| Terraria / tModLoader v2026.09.3.1 | Compile/package: zero warnings/errors; actual client pause-hook probe passes open/closed/multiplayer/options cases and UI dispatcher invocation | Actual in-world freezing, typing/replies while paused, full-width rendering and latest controls |
| Minecraft Java 1.21.11 / Fabric | Earlier build, controller/fake-process checks and JAR inventory | Owned game/runtime and accounts |
| Stardew Valley / SMAPI | Source/project setup and restore | Game assemblies, compile and runtime |
| Unity / Godot / Unreal | Unity 6000.6.8f1: 15 EditMode + 1 PlayMode; Godot 4.7.2 fixture/headless/rendered checks; Unreal source checks only | New transports not engine-runtime-qualified; Unreal editor absent |

All .NET providers implement IChatSession and reuse validation/process helpers. Codex rejects API-key/unknown login modes. Antigravity/Copilot preflight checks capability, not authentication; their buttons are explicit experimental choices. No developer key is supplied. Their [separate documentation](providers/README.md) records limitations. No Antigravity or Copilot inference was performed by the agent.

Live Codex testing is explicitly authorized: **do not ask again**. Use focused requests without API-key fallback. Purchases, distribution licensing and other providers' live requests remain owner actions. The current request exposes the new providers so the owner can test them.

## Local handoff

- Staged artifact: .local/showcase-artifacts/GameChatTerraria.tmod. SHA-256: d5318c7d202c877e2cf55b4691c078e3055f5243f119d8d4e2077ccb39bc0f64.
- Isolated profile: .local/terraria-smoke. Steam launch option: `-tmlsavedirectory "/Users/romant/Documents/Work/game_chat_plugin/.local/terraria-smoke"`. Previous mod/profile files were backed up; personal saves were untouched.
- Rebuild/stage with mods/terraria/build-package.sh and prepare-isolated.sh. Evidence: .local/test-results/terraria-package.log. The [Terraria README](../mods/terraria/README.md) has the manual checklist.
- Live evidence: .local/test-results/codex-live.json (four requests) and codex-gaming-live.json (one restored-consent gaming request). The latest reply identified Terraria, 37/100 health and a Copper Pickaxe, then gave a short relevant suggestion.
- Pause evidence: .local/terraria-pause-probe/result.txt reports UpdateUI invoked=True; closed=False; open=True; multiplayer=False; options=True; pass=True. The actual game loaded the hook. The separate temporary probe restored all flags, loaded no world and contacted no provider; its process was stopped. It tested build b29c8f4; final d5318c7 changes wrapping only. It does not establish a world freeze or chat-open input/reply continuity.
- SDK: /Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet. Set TMPDIR=/tmp to avoid long socket paths. Offline projects: Tests, TestsConsent, TestsAntigravity, TestsCopilot. TestsGamingLive requires an explicit live flag and is excluded from offline checks.
- Codex executable used: /Users/romant/Library/Application Support/Code/agent-host/sdk-cache/codex/0.163.0/darwin-arm64/node_modules/@openai/codex-darwin-arm64/vendor/aarch64-apple-darwin/bin/codex. Earlier 0.167 alpha evidence was a different inspection; report the actual version.
- Other clients: .local/tools/antigravity/agy, .local/tools/copilot/bin/copilot, .local/tools/claude-inspect/claude. The owner has no Claude subscription. Copilot setup is login --web-flow with Copilot Free; no paid upgrade/API key is requested.

Computer control is already enabled for Codex Computer Use. Steam's visible UI belongs to Steam.AppBundle/Steam/Contents/Frameworks/Steam Helper.app; selecting its main process caused the misleading -3811 capture error. The ignored .local/TerrariaCUA.app wrapper makes the game capturable. Pointer-aligned synthetic clicks/keys still failed in the SDL menu, including after foreground activation. Do not repeat permission requests or claim the agent played it. Avoid repeating these probes without new evidence.

## Next work

1. Reload the staged mod: chat should fill available width, include game state automatically and show waiting feedback. In a test world, verify NPC/time freezing while open, typing and replies while paused, Escape resuming, and preservation of a pre-existing menu pause. Check error/Stop/close/provider changes clear waiting state. No JSON or sharing-review step belongs in this flow.
2. Let the owner test Antigravity/Copilot through their buttons. Obtain explicit authorization before agent-driven live requests to them; improve actionable failures without logging private output.
3. Qualify Copilot's experimental in-process runtime for Unity, including native loading, player OAuth and funding/tool boundaries. CLI-dependent distribution still conflicts with Asset Store executable-dependency rules; see [release requirements](release/asset-store.md).
4. Qualify desktop platforms and clean installs before a licensed developer alpha. Engine bindings stay under engines/, shared clients under transports/, showcases under mods/. The old companion is historical research.

Keep checkpoints and focused evidence; do not repeat unchanged suites or completed research. [Provider alternatives](research/free-cli-options.md), [Roblox](engines/roblox.md) and [the plan](PLAN.md) retain other paths. The bounded local Terra continuation job remains configured for at most four attempts every six hours, skips dirty trees and cannot detect exact quota resets. See [development instructions](DEVELOPMENT.md).
