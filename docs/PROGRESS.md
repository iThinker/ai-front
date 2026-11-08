# Progress and handoff

Updated: 2026-11-08.

## Active production iteration

The owner explicitly requested continuing beyond the preview toward Unity Asset Store publication. This work is active; do not treat the older preview checkpoint below as completion.

- Terra completed provider-specific documentation/adapters and a uniform registry, streaming/cancellation, registry-driven companion UI and optional OS vault. Latest integrated offline suite: **47 passing tests**; no real credentials/inference.
- Built and smoke-tested an unsigned macOS arm64 standalone companion on Python 3.13.11. Rebuild after active source changes settle.
- macOS Mono player and WebGL builds succeeded. Real browser/player qualification continues. Android/iOS modules absent; macOS IL2CPP module installation being investigated.
- Browser automation and manual-dispatch-only cross-OS CI preparation are in progress. No remote jobs have been run.
- [Asset Store §1.5.a](release/asset-store.md) blocks executable dependencies. Current companion architecture needs Unity acceptance or a requirement-compatible replacement; do not label source export store-compliant.
- Pending owner clarification: which Muse product, and whether optional gamer-owned API keys are acceptable for providers without supported consumer login. Until answered, those adapters remain honest website/unavailable modes.

Current Terra owners: `provider_architecture` (provider contracts/auth/vault/research), `provider_research` (server/UI/browser QA), `release_packaging` (Unity/platform/build/packaging). Lead owns coordination, root documentation and Git checkpoints. Follow up with these existing agents rather than respawning full-history agents.

## Implemented

- [Research](REQUIREMENTS.md) covers all twelve requirements; [plan](PLAN.md) records milestones, bridge contract, alternatives and release gates.
- Unity UPM package, one-action launcher menu, provider chooser, runtime configuration, bounded snapshots, desktop bridge, sample project and public API guide.
- Separate local companion/browser UI, game/UI capabilities, strict HTTP validation, bounded sessions/history, context preview and revision-bound consent, provider switching, clear/logout.
- Opt-in ChatGPT SIWC adapter: PKCE/state/nonce/JWT verification, refresh/revocation, account-specific model discovery, official SDK streaming. UI currently displays completed replies; progressive rendering and cancellation remain follow-up work.
- Claude official-site fallback only; no direct consumer credentials, cookie scraping, or developer-key mode.
- Memory-only tokens/chat. Sign-in can persist only host/client/subject registration metadata. No provider login or live inference performed.
- Pinned Python dependencies, offline tests, Unity metadata/settings, VS Code tasks, wheel packaging, local continuation helper, contribution and privacy guidance.

## Verified

Environment: macOS arm64, Python 3.9.6, Unity **6000.6.8f1**, active Unity license.

| Check | Result |
| --- | --- |
| Python offline tests | **32 passed**: auth/signature/refresh, provider streams, game/UI separation, consent, limits and in-flight revocation races |
| Unity EditMode | **9 passed**; runtime/editor package compile succeeded |
| Unity → actual companion HTTP | Loopback smoke passed; no AI request |
| Browser with fake provider | Model selection, send/reply, preview, provider switch and clear exercised |
| Public OpenAI discovery GET | Actual Python TLS transport reached issuer/JWKS/revocation metadata; no credentials sent |
| Python wheel | Built with all runtime modules and web assets |
| Editor/whitespace checks | No reported errors |

Local logs: `.local/test-results/` (ignored). The runner fixes Unity's macOS socket-path limit with a short temporary directory. Null-character JSON escaping is checked directly because Unity's test decoder truncates it. Repeat checks only for changes or unresolved concerns.

## Continuation and usage

- Installed macOS job: `dev.ithinker.game-chat.continue`, every **six hours**, **at most four attempts**, no immediate run. This is periodic retry, not exact-reset detection. [Manage/stop](DEVELOPMENT.md#resume-after-an-interruption).
- Existing CLI ChatGPT login, no API-key fallback, one task/hour maximum per invocation, workspace-write sandbox, serialized invocations, skips dirty trees. The CLI binary is available in VS Code's agent-host SDK cache, although absent from PATH.
- User preference: **Terra handles coding/testing; main session plans and coordinates.** Use compact handoffs and focused reads. Terra's final integration/security audit found no additional critical issue and changed scheduled runs to use Terra directly; mocked command-construction checks made no AI requests.
- Git push works. Planning, tooling and the desktop preview are checkpointed on `main`. Final Terra review and Unity metadata/whitespace checks are complete.

## Next unblocked tasks

1. Add bounded stop/cancel generation and progressive replies, preserving revocation/consent guarantees.
2. Bundle the desktop companion to remove the Python prerequisite; start with an unsigned macOS development build.
3. Add authenticated local read-only state queries after exercising snapshots in a real game; do not expose loopback publicly or claim MCP conformance prematurely.

## External release gates

- Owner must manually sign in through the preview to verify real OAuth/model discovery/inference and confirm eligibility for paid game distribution.
- Settle distribution licensing/provider permission before release. No license grant was added automatically.
- Integrated Claude needs an approved consumer-account flow or a separately scoped API-key mode.
- Native overlay, OS credential vault, signed installer/update policy, full localization, controller/screen-reader/IME qualification, IL2CPP and Windows/Linux/mobile/Web/console validation remain outstanding.
- This process/browser boundary cannot protect against malicious same-user software or a compromised OS; see [security](../SECURITY.md).

No paid CI, cloud backend, signing subscription or API credits are required for this local preview.
