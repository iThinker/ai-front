# Progress and handoff

Updated: 2026-11-08. Read [PRODUCT.md](PRODUCT.md) first. CLI-backed in-game chat and real-game showcases are the current priority; outreach is deferred. The product remains one reusable SDK for many publishers and engines.

## Current implementation

- Unity now lives at `engines/unity/com.ithinker.gamechat`, with its sample at `engines/unity/example`. Package references, tools, docs and Git installation paths were updated; generated old caches were removed after checking for open files/user source.
- Godot and Unreal remain under `engines/`. Their source-only UI/session/context foundations do not require the historical companion.
- `transports/dotnet` targets .NET 6 for Stardew and .NET 8 for Terraria; matching the loader's framework removed packaging assembly-unification warnings. `transports/java` supplies the Minecraft binding. Both use bounded stdin/protocol data, process ownership/cancellation, sanitized environments and no developer credentials.
- Claude Code is an explicit experimental transport; every request checks version/required flags. The inspected official 2.1.319 binary passed checksum and macOS signature verification. A read-only status check under the sanitized environment reported logged out; Claude Desktop is installed but its login does not establish CLI login. No credential storage was read/copied and no live inference ran.
- `ClaudeReadinessCheck` and a local diagnostics command check capability then login status, retaining only a boolean and whitelisted auth mode. Unsupported executables skip auth inspection; malformed output, cancellation/deadline and environment stripping are covered by offline process fixtures. Readiness does not prove subscription funding or effective policy/tool isolation.
- Codex has an experimental .NET `IChatSession` adapter and readiness check. Four authorized live synthetic requests passed using CLI 0.163.0 and its reported ChatGPT login: exact reply, JSON health/mana values, retained conversation history and automatically refreshed consented context. Evidence: `.local/test-results/codex-live.json`. Earlier 0.167.0-alpha.3.2 checks were a different inspected binary/version; use the actual version in each report.
- Every Codex send requires recognized ChatGPT mode and forces that login method; API-key/unknown modes are rejected. Requests use stdin, an empty temporary working directory, ephemeral JSONL turns, read-only sandbox and disabled tool features. Live success does not establish provider-side funding accounting, complete tool/managed-policy isolation or commercial distribution permission.
- The owner explicitly authorized as many Codex tests as needed; this permission persists and is now recorded in AGENTS.md. Do not ask again for Codex tests. Use focused requests and no API-key fallback. Other providers and purchases are not covered. The owner has no Claude subscription; Codex remains the active test path.
- Controllers retain up to 20 completed text turns within 64 KiB of serialized history. Failed/stopped partials and raw context snapshots are excluded. Clear/close/provider changes erase history; prior assistant text can still reflect previously shared context until cleared.
- Context is locally previewed, then automatically refreshed only for consented sends. Value changes retain approval without cancelling the current reply; scope/guidance changes revoke it. Invalid refresh aborts rather than using stale data. No screenshot capture or gameplay writes.

## Showcase status

| Target | Verified | Not verified |
| --- | --- | --- |
| Stardew Valley / SMAPI | Source, manifest/project references and .NET 6 alignment; ModBuildConfig restore | Game assemblies absent: mod compilation, loading and gameplay/UI |
| Terraria / tModLoader v2026.09.3.1 | Compile/package with zero warnings/errors; Steam client confirms earlier mod load; owner can open the panel; text capture moved to the draw phase following tModLoader's own input field | Owner reported typing failure. Fix staged; CUA captures menu through local wrapper but synthesized clicks/keys do not reach SDL controls. No world entered by the agent |
| Minecraft Java 1.21.11 / Fabric | Gradle build, controller and fake-process checks, packaged JAR inventory | Gameplay/UI and LAN-transition behavior in an owned game |
| Shared transports | Offline process/controller checks plus four live Codex synthetic requests for text, JSON, history and refreshed context | In-game provider UI, cancellation during inference, provider-side funding accounting, effective managed hooks/policy |
| Moved Unity sample | 15 EditMode and 1 PlayMode tests; UPM resolution and source-package validation | New platform/account qualification |
| Godot / Unreal | Earlier Godot 4.7.2 headless/rendered fixture checks; Unreal source checks | Unreal compilation/UHT/runtime: engine not installed |

Installable local development outputs:

- `.local/showcase-artifacts/GameChatTerraria.tmod` — SHA-256 `9619ed55e9fd57405228e53d4a680e2236ae575f59abc7f5737baca412902f49`. The draw-phase input fix is staged in the isolated profile; previous package is backed up as `Mods/GameChatTerraria.tmod.before-typing-fix`. Build log: `.local/test-results/terraria-package.log`.
- `.local/showcase-artifacts/GameChatMinecraft-1.21.11.jar` — SHA-256 `d95830aeaf67ae87d1962970b64a7db39935dbdb8304744c9e77932a73cc53ad`.

These are development artifacts, not release-qualified mods. Minecraft report: `.local/test-results/minecraft-showcase.json`. Other logs/build evidence remain local. Earlier companion/engine evidence is retained in test documentation and Git history; it is not proof of these mods' gameplay behavior.

## Review fixes and repository hygiene

Fixed stale CLI preflight selection, incomplete consent preview, stale callback queue handling, history accounting, cancellation during preflight, decoded JSON duplicates/depth, and Minecraft private-world checks. The SDK never automatically retries a potentially billable turn.

Terraria now blocks Send after an unavailable or logged-out CLI selection until the player explicitly selects the fixture or a ready CLI. It no longer silently answers through the fixture after a failed CLI selection. Panel button actions release owned text input focus. These changes compiled; in-game behavior still needs verification.

The visible single-player AI Chat button uses the same toggle as O. It is hidden in menus/multiplayer. Codex and Claude have separate choices; the optional client configuration holds only an executable path, with the existing Codex path populated in the ignored isolated profile. No credential or personal installation path ships in source. Provider fixtures cover ordered Codex turns, rejection of tools/post-terminal events, authentication mode, stdin/context/history, cancellation and stripped API environment variables. Deadline failures now report timeout instead of player cancellation.

For the reported inability to type, message/path input now follows tModLoader's text-field lifecycle: capture during drawing, visible focus caret, Enter/Escape release, and bounded text without cutting a surrogate pair. Compilation passes; do not call this gameplay-verified until actual typing is observed.

Unity-generated project-file ignores are scoped to the Unity sample; maintained `.csproj` files are tracked. .NET/Gradle/engine caches and compiled outputs are ignored. The Gradle wrapper is a build-tool dependency with its embedded license; no game binaries or client credentials are committed.

Terraria's new `build-package.sh` builds the shared .NET 8 library and invokes the official loader packager. `prepare-isolated.sh` stages only the project's mod into a marked test profile and prints Steam launch options. Existing personal saves are untouched. `scripts/package_showcase.py` checks the supplied checksum, archive integrity and exact expected inventory before local export; it does not establish runtime qualification or distribution permission.

## Research retained

- [CLI access](research/cli-access.md) remains primary.
- [Aggregators](research/aggregators.md): OpenRouter, Poe, Hugging Face and Puter may route usage to player-owned entitlements/credits, but are not interchangeable with underlying provider subscriptions.
- [Local clients](research/local-model-clients.md): Ollama and LM Studio are alternatives; localhost alone does not prove on-device inference because cloud/remote routing can exist.
- Direct provider and OS-model research remains available. [Outreach](outreach/README.md) is unsent and lower priority; do not resume an outreach campaign automatically.
- [Roblox](engines/roblox.md): published experiences cannot launch a local CLI; Studio localhost support is creator-only. Server HTTP, third-party login/funding and mandated AI moderation require a different qualified connection. No runtime adapter is advertised.
- [Asset Store](release/asset-store.md): the executable-dependency restriction also applies to the prioritized player-installed CLI edition. Prepare developer distribution separately; a marketplace edition still needs a qualifying architecture.
- [Free personal CLI options](research/free-cli-options.md): Copilot's official SDK FAQ points standard usage to Free-tier allowance and documents an experimental in-process native runtime with .NET Standard 2.0 support. This is the strongest next candidate for Unity without a CLI dependency; native loading/auth/funding isolation and game distribution remain unverified. Antigravity and Kiro offer additional free personal CLI paths. Gemini's individual path moved to Antigravity; Qwen's previous free OAuth tier ended. Do not repeat their old free-tier claims.

## Next concrete steps

1. Steam tModLoader is installed and its log confirms GameChatTerraria 0.1 loaded using `-tmlsavedirectory "/Users/romant/Documents/Work/game_chat_plugin/.local/terraria-smoke"`. The owner can open the panel but could not type. Reload the staged input fix, then verify text entry, AI Chat button/O and Codex in a single-player world. Do not edit personal saves or bypass Steam initialization.
2. Computer control is already enabled: macOS Privacy & Security → Device Control and Data Access → Codex Computer Use. Target `Steam.AppBundle/Steam/Contents/Frameworks/Steam Helper.app` for Steam's visible UI; targeting its main process caused `-3811`. The ignored `.local/TerrariaCUA.app` wrapper makes the unbundled game capturable using its installed official runtime and isolated profile. Startup can outlast initial CUA timeouts. Several pointer-aligned clicks/keys, including after Finder foreground activation, did not affect the SDL menu. An asynchronous question asks the owner to click Single Player once and report whether the character screen opens. No additional macOS permission is requested and no gameplay test passed yet.
3. Codex live testing is authorized and four synthetic requests passed. Continue in-game input/context/cancellation verification. Antigravity CLI 1.5.3 is installed at `.local/tools/antigravity/agy`; strict/deny initialization passes, actual login/inference and inherited hooks remain unverified. A one-message Antigravity test authorization question is pending. Copilot CLI 1.0.107 is installed at `.local/tools/copilot/bin/copilot`; the owner received `login --web-flow` instructions and can enable Copilot Free without purchasing a plan. No Antigravity/Copilot inference has run. Do not read/copy authentication files.
4. Fix actual runtime findings, verify provider account/tool/funding behavior and prepare a licensed developer alpha before advertising compatibility. Then connect the validated contract to Unity, qualify Windows/Linux and add a second qualified provider. Keep Asset Store eligibility as a separate gate; see [plan](PLAN.md).

## Working rules

Terra implements/tests; the main session coordinates and reviews. Reuse focused evidence and do not repeat unchanged historical suites. Commit checkpoints and update this ledger after material changes. Four live Codex requests were explicitly authorized and performed; no game purchase, account login, other-provider inference or remote paid CI was performed by the agent.

The bounded local continuation job remains configured for Terra, at most four attempts every six hours, skipping dirty trees and with no API-key fallback. It cannot detect exact quota resets. See [development instructions](DEVELOPMENT.md) to inspect or stop it.
