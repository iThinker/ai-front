# Progress and handoff

Updated: 2026-11-08. Read [PRODUCT.md](PRODUCT.md) first. CLI-backed in-game chat and real-game showcases are the current priority; outreach is deferred. The product remains one reusable SDK for many publishers and engines.

## Current implementation

- Unity now lives at `engines/unity/com.ithinker.gamechat`, with its sample at `engines/unity/example`. Package references, tools, docs and Git installation paths were updated; generated old caches were removed after checking for open files/user source.
- Godot and Unreal remain under `engines/`. Their source-only UI/session/context foundations do not require the historical companion.
- `transports/dotnet` targets .NET 6 and is shared by Stardew/Terraria. `transports/java` supplies the Minecraft binding. Both use bounded stdin/protocol data, process ownership/cancellation, sanitized environments and no developer credentials.
- Claude Code is an explicit experimental transport; every request checks version/required flags. The inspected official 2.1.319 binary passed checksum and macOS signature verification. Only help/version/preflight ran; no account inspection or live inference.
- Codex has a read-only compatibility diagnostic. The inspected CLI reports 0.167.0-alpha.3.2; effective tool/managed-policy isolation remains unverified, so no chat adapter is enabled. Do not describe this as proof that Codex cannot chat.
- Controllers retain up to 20 completed text turns within 64 KiB of serialized history. Failed/stopped partials and raw context snapshots are excluded. Clear/close/provider changes erase history; prior assistant text can still reflect previously shared context until cleared.
- Context is locally previewed, then automatically refreshed only for consented sends. Value changes retain approval without cancelling the current reply; scope/guidance changes revoke it. Invalid refresh aborts rather than using stale data. No screenshot capture or gameplay writes.

## Showcase status

| Target | Verified | Not verified |
| --- | --- | --- |
| Stardew Valley / SMAPI | Source, manifest/project references and .NET 6 alignment; ModBuildConfig restore | Game assemblies absent: mod compilation, loading and gameplay/UI |
| Terraria / tModLoader v2026.09.3.1 | Compile with zero warnings/errors; official headless `.tmod` packaging; package/DLL hashes and contents | Loading, UI and gameplay in an owned game |
| Minecraft Java 1.21.11 / Fabric | Gradle build, controller and fake-process checks, packaged JAR inventory | Gameplay/UI and LAN-transition behavior in an owned game |
| Shared transports | Fake-process checks for consent, history, malformed/oversized output, fragmented events, tools, env stripping, preflight, timeout/cancel/stale output | Live inference, billing identity, effective managed hooks/policy |
| Moved Unity sample | 15 EditMode and 1 PlayMode tests; UPM resolution and source-package validation | New platform/account qualification |
| Godot / Unreal | Earlier Godot 4.7.2 headless/rendered fixture checks; Unreal source checks | Unreal compilation/UHT/runtime: engine not installed |

Installable local development outputs:

- `.local/showcase-artifacts/GameChatTerraria.tmod` — SHA-256 `d34c723cee7fc4f069f41d5e6fe81c1281a011ef7ad821c0fca7d79b3814255d`.
- `.local/showcase-artifacts/GameChatMinecraft-1.21.11.jar` — SHA-256 `d95830aeaf67ae87d1962970b64a7db39935dbdb8304744c9e77932a73cc53ad`.

These are development artifacts, not release-qualified mods. Minecraft report: `.local/test-results/minecraft-showcase.json`. Other logs/build evidence remain local. Earlier companion/engine evidence is retained in test documentation and Git history; it is not proof of these mods' gameplay behavior.

## Review fixes and repository hygiene

Fixed stale CLI preflight selection, incomplete consent preview, stale callback queue handling, history accounting, cancellation during preflight, decoded JSON duplicates/depth, and Minecraft private-world checks. The SDK never automatically retries a potentially billable turn.

Unity-generated project-file ignores are scoped to the Unity sample; maintained `.csproj` files are tracked. .NET/Gradle/engine caches and compiled outputs are ignored. The Gradle wrapper is a build-tool dependency with its embedded license; no game binaries or client credentials are committed.

## Research retained

- [CLI access](research/cli-access.md) remains primary.
- [Aggregators](research/aggregators.md): OpenRouter, Poe, Hugging Face and Puter may route usage to player-owned entitlements/credits, but are not interchangeable with underlying provider subscriptions.
- [Local clients](research/local-model-clients.md): Ollama and LM Studio are alternatives; localhost alone does not prove on-device inference because cloud/remote routing can exist.
- Direct provider and OS-model research remains available. [Outreach](outreach/README.md) is unsent and lower priority; do not resume an outreach campaign automatically.

## Next concrete steps

1. Obtain an installed owned game/path and matching loader. A question asking the owner's preferred first target is pending; do not assume ownership or purchase a game. Stardew needs its actual folder to compile.
2. Follow [setup](showcase/tools-and-live-testing.md) and [manual checks](showcase/manual-testing.md): fixture first, then explicit owner login and live-usage authorization. The inspected Claude executable is `.local/tools/claude-inspect/claude`; the owner can run `auth login`. Do not read/copy authentication files.
3. Fix real-game findings, then qualify supported OSes, UI/input/accessibility, clean install and distribution. Do not claim full production readiness from current tests.
4. Further CLI/provider transports need verified account, tool and funding behavior; preserve zero vendor/developer inference liability. Marketplace restrictions and licensing remain release considerations, not reasons to stop safe local development.

## Working rules

Terra implements/tests; the main session coordinates and reviews. Reuse the current paths and focused evidence; do not repeat unchanged historical suites. Commit checkpoints and update this ledger after material changes. No live AI request, game purchase, account login or remote paid CI was performed.

The bounded local continuation job remains configured for Terra, at most four attempts every six hours, skipping dirty trees and with no API-key fallback. It cannot detect exact quota resets. See [development instructions](DEVELOPMENT.md) to inspect or stop it.
