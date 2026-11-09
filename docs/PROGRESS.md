# Progress and handoff

Updated: 2026-11-08. Product: reusable multi-engine SDK embedded by many independent game developers. Unity is the first engine and Asset Store is an initial distribution channel, not the entire product scope. Read [PRODUCT.md](PRODUCT.md) first.

## Current iteration checkpoint

- Corrected all outreach to reusable multi-engine SDK distribution, many publishers/games, player-owned funding and automatic consented JSON context. Public non-billable client IDs are allowed; shared billable or confidential secrets are not. Drafts remain unsent.
- Added [delegated-access research](research/delegated-access.md): Google/Meta/GitHub/Spotify analogies; public client IDs versus user credentials and billing; SDK-wide versus per-game registrations. Hugging Face is a conditional limited-credit candidate; Qwen/Kimi/Z.ai/MiniMax coding plans do not establish general game access.
- Added source-only engine integrations following [one public contract](engines/contract.md). No new live provider integration, helper executable or website chat handoff is implied by these foundations.
- **Unity:** new in-game panel/session, provider sign-in hook, offline fixture and default menu. **15 EditMode and 1 PlayMode tests passed** in Unity 6000.6.8f1. Uses Unity Newtonsoft JSON for strict parsing; notices/dependencies updated. Visual UI qualification remains separate.
- **Godot:** addon/editor integration and offline demo imported and tested in Godot 4.7.2; focused contract/lifecycle/limit tests passed. Rendered demo inspected; explicitly labelled fixture. Provider events must arrive on the game thread.
- **Unreal:** source-only runtime plugin, UMG widget and automation scenarios written. Descriptor/source checks passed. Unreal is absent; UHT, compilation and automation are **not run**.
- Context is captured locally for review on open, then automatically refreshed before consented sends. Value-only changes retain approval and do not cancel an in-flight reply; new fields/types/guidance require review. Revoking stops automatic capture and clears context. Missing/invalid refresh aborts the send instead of using stale data. Screenshots are not required.
- Review fixes cover decoded duplicate JSON keys, combined size/depth limits, bounded replies/history, request deadlines, main-thread callback handling, reentrant close and stale-event suppression.

The user-requested [CLI research](research/cli-access.md) was completed after the engine checkpoint. It covers Codex, Claude Code, Gemini CLI, Copilot and Qwen Code, with separate provider pages and official setup links. Claude Code's published unmodified-client hosting permission and Copilot's local-CLI SDK are promising; terms, funding and tool-isolation conditions must be respected. Codex's app-server authentication restriction is explicit; other unresolved interpretations are questions, not invented blanket prohibitions. Only Codex version/help was inspected locally; no CLI inference, login or credential access occurred. This is an optional desktop mode, not a mandatory dependency or implemented transport.

## Latest decisions and research

- [Features](FEATURES.md) are now high-level and provider-neutral. Current runtime code remains a companion-based research prototype, not the intended release design.
- [Architecture](research/in-game-architecture.md): the earlier executable restriction was caused by our chosen companion design. Replace it; do not keep developing mandatory helper installation. Game-pushed snapshots on chat open are the primary context route; MCP is optional, not required.
- [Subscription research](research/subscription-access.md): Poe documents public-client OAuth and use of the player's subscription points, with no manual key entry or developer inference bill. Commercial Unity terms/native callbacks remain to confirm. OpenAI documents eligible plan usage, with commercial access restricted. Neither establishes a provider-hosted chat widget or every original privacy requirement.
- [OS research](research/platform-assistants.md): Apple's on-device model is a plausible optional Unity-native path. A read-only Swift availability probe compiled and returned available on this Mac; no inference, settings change or download occurred. Android/Windows/browser options have narrower hardware/access conditions.
- [Outreach drafts](outreach/README.md): nine concise requests with verified official contact routes, all unsent. Muse remains unidentified.
- No developer-paid or manually configured API-key fallback is planned. An OAuth-issued credential charged to the player's existing entitlement is a different mechanism and remains a candidate.

The evidence below describes the research prototype; it does not validate a new in-game implementation.

## Implemented

- Unity package, runtime settings/provider allowlist, demo scene, read-only snapshots, desktop bridge, website fallbacks and source export validation.
- Separate provider adapters and [documentation](providers/README.md) behind a uniform capability/stream/cancel interface.
- ChatGPT account flow, live model discovery, progressive replies, Stop, clear/logout, and opt-in OS vault. No real provider login/inference performed.
- Optional Claude Desktop MCP connector: one read-only context tool, separate code-matched approval, short expiry and revocation. Claude owns its login/chat. SDK roundtrip tested; real Desktop account setup remains manual.
- Gemini/Grok/DeepSeek website fallback adapters and API feasibility research. No direct API-key or consumer-OAuth integration is claimed. Muse requires product identification.
- Strict local capabilities/HTTP validation, bounded data/history, context consent, no hosted project backend or telemetry.
- Standalone unsigned macOS companion, license inventory, Unity source candidate, bounded manual GitHub workflow and repeatable browser/platform QA.

## Latest evidence

Environment: macOS arm64, Unity **6000.6.8f1**, Python **3.9.6 / 3.13.11**.

| Check | Actual result |
| --- | --- |
| Core Python suites | 53 discovered on each Python version: **52 passed, 1 optional MCP skip** |
| Official MCP SDK 2.3 roundtrip | Passed separately on Python 3.13; real stdio client/server with fake companion |
| Unity EditMode | **10 passed** |
| macOS players | Final Mono and IL2CPP builds passed eight-second headless startup checks |
| WebGL | Final build loaded in real headless Chromium; desktop bridge remains unavailable on Web |
| URP 17.6.0 | Isolated project import, package compile and launcher instantiation passed; visuals untested |
| Companion browser | Streaming, Stop, consent changes, provider routing, code-matched grants, inert untrusted text and logout passed; external network blocked |
| Native macOS Keychain | Isolated synthetic record set/read/delete/absence passed; no real account records accessed |
| Standalone companion | Rebuilt unsigned binary passed health/assets/malformed-input smoke; optional MCP SDK excluded |
| Source candidate | Export/notice/secret-pattern/executable checks passed; owner license and distribution approval still required |

Exact hashes and evidence paths: `.local/test-results/qualification.json`. Final source digest is `f5a5ce4b4d4ab7ec29de14b733e5a3078cf25a9ebe743f2bc533547e33cae8fb`. The report distinguishes the prior Python-test snapshot from the later sample-build/scene-only changes and final player rebuilds. The builder now reuses its scene; final builds preserve the source digest. Logs/artifacts remain local and ignored by Git.

Fixed during review: unknown-provider validation bypass, stale vault restoration after failed deletion/re-enable, cancellation/revocation races, and build-time source-scene regeneration. Do not repeat completed checks without changed code or a new concern.

## Release decisions and manual tests

1. **Release architecture:** implement the selected in-game design. The old companion's executable-dependency problem does not establish a blanket blocker for Unity plugins. Review the UI/privacy boundary and normal store requirements; do not pursue a required helper as the release route.
2. **Provider access:** manually validate eligible ChatGPT sign-in/inference and Claude Desktop pairing. Confirm commercial distribution rights. Follow [account tests](testing/account-flows.md); automation must not use real credentials/AI allowances without owner action.
3. **Scope clarification:** identify Muse. Funding is now settled: player-entitled access without developer-funded inference or manual API-key setup. No invented consumer login flows.
4. **Platforms:** Windows/Linux CI is prepared but not run; confirm included-minute/billing limits before manual dispatch. Android/iOS modules are absent. Mobile/Web/consoles need a compatible architecture, not only compilation. See [matrix](testing/platform-qualification.md).
5. **Publication:** owner chooses license/distribution rights, publisher identity, signing/notarization and final upload. Review the [listing draft](release/listing-draft.md) and official validator results before submission.

## Next work

1. Select and validate an optional official-CLI prototype using the documented interfaces and funding/tool controls. Do not perform live inference, credential extraction or accidental API billing. Keep setup opt-in and chat in-game.
2. Select a provider-authorized user-entitlement transport for the source-only engine session contract; confirm multi-publisher registration and commercial terms. Owner handles provider registration, outreach and live use.
3. Qualify real account/native callbacks and engine targets; Unreal requires an installed licensed editor before compilation claims. Continue UI accessibility/localization and new-platform testing against actual changed components.
4. Evaluate the optional on-device system model path independently; it does not supply a personal cloud subscription or hosted assistant UI.

## Continuing efficiently

Terra owns implementation/testing; the main session plans, coordinates and reviews. Reuse compact handoffs and focused reads. Current iteration workers completed their tasks. Source and documentation are checkpointed on `main`; candidate binaries and detailed evidence remain local. Continue from the release gates above, not the old MVP backlog.

The installed macOS job `dev.ithinker.game-chat.continue` retries every six hours, up to four attempts. It runs Terra through existing ChatGPT CLI login, skips dirty trees, uses a one-hour timeout, and has no API-key fallback. It cannot know exact reset times. [Manage or stop it](DEVELOPMENT.md#resume-after-an-interruption). No remote CI, paid service or live provider inference was run.
