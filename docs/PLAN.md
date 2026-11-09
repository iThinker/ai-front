# Execution plan

Status: implementation started, 2026-11-08. See [progress](PROGRESS.md) for verified results and the next task.

## Current product direction

The owner clarified that no standalone companion or extra executable is wanted. The [in-game architecture decision](research/in-game-architecture.md) supersedes the companion-based release direction below. Use player-entitled sign-in, push game snapshots when chat opens, and treat MCP as optional. Developer-billed inference and manual API-key fallbacks are outside scope. Investigate [subscription access](research/subscription-access.md) and [OS models](research/platform-assistants.md) before further runtime implementation; retain the tested companion as research infrastructure only.

## Production iteration

The release target is Unity Asset Store publication. The initial desktop preview is a checkpoint, not completion. Current work is split into narrow Terra assignments:

1. Provider adapters: one uniform contract, isolated code and documentation per provider, capability-driven behavior, stream/cancel support.
2. Companion: registry-driven UI, progressive replies, cancellation, consent and session-race qualification.
3. Release engineering: standalone development bundle, Unity demo/export tooling, actual platform builds, automated checks and explicit manual test cases.
4. Lead: concise [features](FEATURES.md), provider/release decisions, evidence review, checkpointing and coordination.

The companion-based iteration below records completed research work. Its [executable dependency problem](release/asset-store.md) does not apply inherently to the newly intended in-game design. New provider modes still need official entitlement, native-client and distribution support; unsupported personal-account access remains clearly unavailable.

## Product decisions

Build a Unity Package Manager package and a separate local desktop companion. The game supplies configuration and explicitly selected state; the companion owns chat UI, provider traffic, and credentials. There is no hosted project backend. Provider websites are a clearly labelled fallback, with no automatic context transfer.

OpenAI now documents Sign in with ChatGPT for eligible open-source/local apps. Commercial game eligibility remains a release gate. Anthropic does not permit third-party Claude.ai login; Claude uses the official website until an approved integration exists. Never reuse another application's OAuth client, scrape cookies, or represent a website launch as integrated chat.

The first runnable deliverable is a desktop development preview, not a promise of support on every Unity target. Unity supplies a launcher, provider chooser, configuration, and an optional read-only state snapshot. The browser-hosted companion supplies the default conversation UI outside the game process. Native overlay, mobile, Web, and console adapters need separate qualification.

## Milestones and acceptance

| ID | Work | Acceptance / fallback | Dependencies |
| --- | --- | --- | --- |
| P0 | Research all 12 requirements, provider policy, platforms, privacy and model discovery | Dated primary sources; explicit feasibility matrix and unresolved release gates | None |
| P1 | Repository, local verification, Unity sample, reproducible dependency setup | Clean checkout can run offline tests; no paid CI or inference required | None |
| P2 | Engine-neutral public C# configuration and Unity package | One editor menu action creates working launcher; runtime allowlist/locale/placement/size/guidance/state; graceful unsupported-platform behavior | Protocol below |
| P3 | Local companion and default browser UI | Separate game and UI capabilities; origin/host checks; no transcripts or tokens in game responses; provider switching, clear chat, consent preview | Protocol below |
| P4 | ChatGPT account adapter | PKCE/state/nonce, verified JWT, dynamic registration, refresh, logout, live model list, official SDK streaming with completion check; no model names embedded | Official eligibility and login for live test |
| P5 | Claude fallback | Opens official Claude site on user action; no tokens, messages, or hidden context transfer | P2/P3 |
| P6 | Read-only context bridge | Allowlisted bounded snapshots, opt-in sharing, guidance separate from untrusted state; reject arbitrary URLs, commands and tools | P2/P3 |
| P7 | Security and functional qualification | Adversarial local HTTP/auth tests, provider mock tests, Unity EditMode tests and sample compile; document untested OSes | P2–P6 |
| P8 | Resume workflow | Durable task ledger and bounded local resume helper; detect no credentials/CLI, no paid fallback, no reset-time guesses | Local tool availability |
| P9 | Release packaging | Signed installers and platform validation, provider eligibility, accessibility/IME/controller testing, privacy notice, versioned artifacts | P7 and external gates |

## Parallel implementation assignments

1. Unity agent: P2/P5 and C# tests, only `Packages/` and `samples/`. Use the bridge contract below; no provider SDK or credentials inside Unity.
2. Companion agent: P3/P6, only `companion/game_chat_companion/server.py`, `__main__.py`, `web/`, and server tests. Coordinate with the provider agent on its public Python interface.
3. Provider agent: P4, only provider/auth Python modules, dependency manifest and provider tests. Never call live inference or log in unattended.
4. Lead: planning, research synthesis, coordination, review, checkpoints and push. Delegate implementation and verification to Terra with narrow handoffs. Agents save changes frequently; lead owns Git commits.

## Local bridge v1 (public integration contract)

Development companion binds **127.0.0.1:47653**, with no LAN listener and no CORS. All JSON bodies are limited to 64 KiB. Requests with foreign `Host` or any `Origin` on game routes are rejected. Unity HTTP timeout: 5 seconds. Only desktop builds use the bridge.

`POST /v1/game-sessions` accepts:

```json
{"protocolVersion":1,"gameId":"example.adventure","displayName":"Example Adventure","guidance":"Explain mechanics without spoilers.","allowedProviders":["chatgpt","claude"],"locale":"en","state":{"location":"Harbor"}}
```

Response: `{"sessionId":"opaque","updateToken":"opaque"}`. This is a **game-write capability**, never a credential for the UI or AI provider. `PUT /v1/game-sessions/{id}` replaces configuration/snapshot with the same schema. `POST /v1/game-sessions/{id}/open` accepts `{"provider":"chatgpt"}` and opens the companion UI through the companion process; `DELETE /v1/game-sessions/{id}` revokes that game session. These three operations require `Authorization: Bearer <updateToken>`. Responses are status only (`{"ok":true}`). No route reads conversations, credentials, or account identifiers back into Unity. `GET /health` returns only protocol version/readiness.

Validation: nonempty game ID ≤128 chars, display name ≤128, guidance ≤16384, locale ≤35, nonempty unique allowlist drawn from registered provider IDs, ≤32 state entries, each key ≤64 and value ≤2048 chars. `GET /providers` exposes non-sensitive provider metadata. Configuration is copied and replaced atomically. Reject unknown fields and providers. Runtime state is data, never executable instructions. No arbitrary URL, file, shell or mutable-tool execution. The optional Claude Desktop context connector uses separately approved, expiring read-only grants.

The companion generates an independent random browser capability that is never returned to game routes. It opens its UI with that capability in the URL fragment, removes the fragment in the browser, uses authenticated same-origin UI requests, and never logs URLs/tokens/chat. Credentials are memory-only unless the player explicitly enables the supported OS vault; there is no plaintext fallback.

## Alternatives and next features

- **Personal accounts unavailable:** open the provider's official website. Adding gamer-owned API keys is a separate future mode with explicit billing; developer-owned keys remain out of v1.
- **No supported desktop companion:** show a platform-specific unavailable state and an optional official-site launch where the platform permits. Never silently reduce isolation by embedding chat in Unity.
- **Models:** discover from the account API, preserve provider order and labels, require selection; no guessed model or tuning parameter. Failure to discover models disables sending with actionable retry.
- **MCP:** start with bounded snapshots. Later add authenticated local read-only resources/tools; avoid exposing a local server to the public internet. Hosted MCP is currently unsupported on the ChatGPT plan route.
- **Platform reach:** qualify macOS first on this machine, then Windows/Linux; mobile native sessions, Web separate origin, and consoles require their own adapters and platform approvals.
- **High-value defaults:** explicit context-sharing consent and preview, no analytics or disk transcripts, bounded sessions/history, clear chat/logout, visible quota/auth errors, provider switching without copying conversations.
- **Shipping:** use local tests first. Optional free GitHub Actions may be added later; no required cloud service, signing payment, or API credits for development.

## Release gates

Provider permission for commercial distribution; successful real-account sign-in and streaming test; isolated native credential storage and signing; supported OS build/test matrix; Unity IL2CPP validation; browser UI accessibility/controller/IME testing; consent and age/store policy review; security review of local capabilities. Source-level encapsulation does not protect against hostile same-user software, debugger access, or a compromised OS.
