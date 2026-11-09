# Progress and handoff

Updated: 2026-11-08. Target: Unity Asset Store publication. Engineering qualification has advanced beyond the first preview; publication remains blocked by architecture/provider decisions and manual account/device evidence.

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

1. **Unity acceptance:** [current Asset Store rules prohibit executable dependencies](release/asset-store.md), including separate downloads. Obtain a written decision or approve a replacement architecture that preserves requirements. Moving the companion elsewhere is not a solution.
2. **Provider access:** manually validate eligible ChatGPT sign-in/inference and Claude Desktop pairing. Confirm commercial distribution rights. Follow [account tests](testing/account-flows.md); automation must not use real credentials/AI allowances without owner action.
3. **Scope clarification:** identify Muse and decide whether optional gamer-owned API keys are acceptable where consumer login is unavailable. Do not invent login flows or enable that billing mode by assumption.
4. **Platforms:** Windows/Linux CI is prepared but not run; confirm included-minute/billing limits before manual dispatch. Android/iOS modules are absent. Mobile/Web/consoles need a compatible architecture, not only compilation. See [matrix](testing/platform-qualification.md).
5. **Publication:** owner chooses license/distribution rights, publisher identity, signing/notarization and final upload. Review the [listing draft](release/listing-draft.md) and official validator results before submission.

## Remaining engineering

- Runtime UI localization, controller/IME/screen-reader and visual qualification for claimed platforms.
- Clean-machine install/update/uninstall, signed artifacts and real-account restart/revocation checks.
- Further direct provider modes only after authentication/billing decisions; native/mobile architecture only after the distribution/privacy tradeoff is agreed.

## Continuing efficiently

Terra owns implementation/testing; the main session plans, coordinates and reviews. Reuse compact handoffs and focused reads. Current iteration workers completed their tasks. Source and documentation are checkpointed on `main`; candidate binaries and detailed evidence remain local. Continue from the release gates above, not the old MVP backlog.

The installed macOS job `dev.ithinker.game-chat.continue` retries every six hours, up to four attempts. It runs Terra through existing ChatGPT CLI login, skips dirty trees, uses a one-hour timeout, and has no API-key fallback. It cannot know exact reset times. [Manage or stop it](DEVELOPMENT.md#resume-after-an-interruption). No remote CI, paid service or live provider inference was run.
