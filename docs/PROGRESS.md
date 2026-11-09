# Progress and handoff

Updated: 2026-11-08. Read [PRODUCT.md](PRODUCT.md) first. CLI-backed in-game chat and real-game showcases are the current priority; outreach is deferred. The product remains one reusable SDK for many publishers and engines.

## Current implementation

- Unity now lives at `engines/unity/com.ithinker.gamechat`, with its sample at `engines/unity/example`. Package references, tools, docs and Git installation paths were updated; generated old caches were removed after checking for open files/user source.
- Godot and Unreal remain under `engines/`. Their source-only UI/session/context foundations do not require the historical companion.
- `transports/dotnet` targets .NET 6 for Stardew and .NET 8 for Terraria; matching the loader's framework removed packaging assembly-unification warnings. `transports/java` supplies the Minecraft binding. Both use bounded stdin/protocol data, process ownership/cancellation, sanitized environments and no developer credentials.
- Claude Code is an explicit experimental transport; every request checks version/required flags. The inspected official 2.1.319 binary passed checksum and macOS signature verification. A read-only status check under the sanitized environment reported logged out; Claude Desktop is installed but its login does not establish CLI login. No credential storage was read/copied and no live inference ran.
- `ClaudeReadinessCheck` and a local diagnostics command check capability then login status, retaining only a boolean and whitelisted auth mode. Unsupported executables skip auth inspection; malformed output, cancellation/deadline and environment stripping are covered by offline process fixtures. Readiness does not prove subscription funding or effective policy/tool isolation.
- Codex has a read-only compatibility diagnostic. The inspected CLI reports 0.167.0-alpha.3.2; effective tool/managed-policy isolation remains unverified, so no chat adapter is enabled. Do not describe this as proof that Codex cannot chat.
- Controllers retain up to 20 completed text turns within 64 KiB of serialized history. Failed/stopped partials and raw context snapshots are excluded. Clear/close/provider changes erase history; prior assistant text can still reflect previously shared context until cleared.
- Context is locally previewed, then automatically refreshed only for consented sends. Value changes retain approval without cancelling the current reply; scope/guidance changes revoke it. Invalid refresh aborts rather than using stale data. No screenshot capture or gameplay writes.

## Showcase status

| Target | Verified | Not verified |
| --- | --- | --- |
| Stardew Valley / SMAPI | Source, manifest/project references and .NET 6 alignment; ModBuildConfig restore | Game assemblies absent: mod compilation, loading and gameplay/UI |
| Terraria / tModLoader v2026.09.3.1 | Compile/package with zero warnings/errors; owned Steam Terraria located; isolated server startup/package discovery; repeatable build and profile staging | Direct client stopped at Steam initialization before mod loading. Install/start tModLoader via Steam; actual UI/gameplay and live account tests |
| Minecraft Java 1.21.11 / Fabric | Gradle build, controller and fake-process checks, packaged JAR inventory | Gameplay/UI and LAN-transition behavior in an owned game |
| Shared transports | Fake-process checks for consent, history, malformed/oversized output, fragmented events, tools, env stripping, preflight, timeout/cancel/stale output | Live inference, billing identity, effective managed hooks/policy |
| Moved Unity sample | 15 EditMode and 1 PlayMode tests; UPM resolution and source-package validation | New platform/account qualification |
| Godot / Unreal | Earlier Godot 4.7.2 headless/rendered fixture checks; Unreal source checks | Unreal compilation/UHT/runtime: engine not installed |

Installable local development outputs:

- `.local/showcase-artifacts/GameChatTerraria.tmod` — SHA-256 `061c7e696f663e123117dded7384d83789b751eba60606990efea1ede8b13118`.
- `.local/showcase-artifacts/GameChatMinecraft-1.21.11.jar` — SHA-256 `d95830aeaf67ae87d1962970b64a7db39935dbdb8304744c9e77932a73cc53ad`.

These are development artifacts, not release-qualified mods. Minecraft report: `.local/test-results/minecraft-showcase.json`. Other logs/build evidence remain local. Earlier companion/engine evidence is retained in test documentation and Git history; it is not proof of these mods' gameplay behavior.

## Review fixes and repository hygiene

Fixed stale CLI preflight selection, incomplete consent preview, stale callback queue handling, history accounting, cancellation during preflight, decoded JSON duplicates/depth, and Minecraft private-world checks. The SDK never automatically retries a potentially billable turn.

Terraria now blocks Send after an unavailable or logged-out CLI selection until the player explicitly selects the fixture or a ready CLI. It no longer silently answers through the fixture after a failed CLI selection. Panel button actions release owned text input focus. These changes compiled; in-game behavior still needs verification.

Unity-generated project-file ignores are scoped to the Unity sample; maintained `.csproj` files are tracked. .NET/Gradle/engine caches and compiled outputs are ignored. The Gradle wrapper is a build-tool dependency with its embedded license; no game binaries or client credentials are committed.

Terraria's new `build-package.sh` builds the shared .NET 8 library and invokes the official loader packager. `prepare-isolated.sh` stages only the project's mod into a marked test profile and prints Steam launch options. Existing personal saves are untouched. `scripts/package_showcase.py` checks the supplied checksum, archive integrity and exact expected inventory before local export; it does not establish runtime qualification or distribution permission.

## Research retained

- [CLI access](research/cli-access.md) remains primary.
- [Aggregators](research/aggregators.md): OpenRouter, Poe, Hugging Face and Puter may route usage to player-owned entitlements/credits, but are not interchangeable with underlying provider subscriptions.
- [Local clients](research/local-model-clients.md): Ollama and LM Studio are alternatives; localhost alone does not prove on-device inference because cloud/remote routing can exist.
- Direct provider and OS-model research remains available. [Outreach](outreach/README.md) is unsent and lower priority; do not resume an outreach campaign automatically.
- [Roblox](engines/roblox.md): published experiences cannot launch a local CLI; Studio localhost support is creator-only. Server HTTP, third-party login/funding and mandated AI moderation require a different qualified connection. No runtime adapter is advertised.
- [Asset Store](release/asset-store.md): the executable-dependency restriction also applies to the prioritized player-installed CLI edition. Prepare developer distribution separately; a marketplace edition still needs a qualifying architecture.

## Next concrete steps

1. Terraria is installed at `/Users/romant/Library/Application Support/Steam/steamapps/common/Terraria`. No Steam tModLoader manifest was found. The owner has received instructions to install the free loader and set `-tmlsavedirectory "/Users/romant/Documents/Work/game_chat_plugin/.local/terraria-smoke"`. Do not bypass Steam initialization; use its normal launch route. The downloaded release's server discovered the mod but cannot load a client-only mod.
2. Computer Use reports missing permissions; GUI/menu testing could not proceed. After computer control is enabled, or through owner manual testing, create a new isolated single-player character/world and exercise the fixture UI and lifecycle.
3. The owner must sign into `.local/tools/claude-inspect/claude auth login` separately from Claude Desktop. Follow [setup](showcase/tools-and-live-testing.md) for a short plain live turn then consented health/mana JSON. Automated live usage still requires explicit owner authorization. Do not read/copy authentication files.
4. Fix actual runtime findings, verify provider account/tool/funding behavior and prepare a licensed developer alpha before advertising compatibility. Then connect the validated contract to Unity, qualify Windows/Linux and add a second qualified provider. Keep Asset Store eligibility as a separate gate; see [plan](PLAN.md).

## Working rules

Terra implements/tests; the main session coordinates and reviews. Reuse the current paths and focused evidence; do not repeat unchanged historical suites. Commit checkpoints and update this ledger after material changes. No live AI request, game purchase, account login or remote paid CI was performed. A CLI status check and an isolated game-client launch attempt were performed; do not repeat the earlier claim that neither occurred.

The bounded local continuation job remains configured for Terra, at most four attempts every six hours, skipping dirty trees and with no API-key fallback. It cannot detect exact quota resets. See [development instructions](DEVELOPMENT.md) to inspect or stop it.
