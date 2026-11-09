# Product brief

This is a reusable AI chat plugin/SDK for independent game developers, not a particular game. Unity is the first engine integration; Godot, Unreal Engine and other engines are part of the same product. Distribution through an engine marketplace is a delivery channel, not the product's scope.

Current priority: player-installed official CLI access and real-game showcase mods. Direct APIs, aggregators and on-device models remain researched alternatives. Outreach is deferred; keep existing drafts, but do not make sending them a routine task or a prerequisite for local development.

## Required player experience

1. The player opens chat from inside a game.
2. They connect their own eligible AI provider account. Provider-approved authentication must return to the game; an external website or assistant app is not the chat experience we are building.
3. They chat inside the game, using their own provider entitlement. Neither the SDK vendor nor the game developer funds inference.
4. Game context is on by default. Opening chat prepares selected read-only game state and developer guidance; messages include fresh context automatically. Players do not review JSON, approve schemas or enable sharing. JSON remains an internal transport format; no screenshot, OCR or MCP server is required.
5. They can switch supported providers, stop a reply, clear chat and disconnect. The chat focuses typing, shows when a reply is pending, and pauses single-player gameplay where the host supports it.

## Product boundaries

- No SDK-operated companion/relay, shared billable key or manually entered user API key. The prioritized desktop CLI mode explicitly depends on a player-installed official provider client; do not silently install one or make that requirement universal across other transports.
- A provider-designated **public, non-billable application/client identifier** may ship with a game for attribution. It must not grant billing, administrative or confidential-client privileges. A private app secret is not made safe merely by calling it an attribution key.
- OAuth can issue a user credential internally. The decisive questions are whose entitlement it authorizes, who can incur charges, and whether the provider permits this distributed SDK use.
- Prefer direct personal-provider integration. An intermediary or aggregator is not a default workaround; evaluate it separately, including whether it requires a new account or credits rather than the player's existing provider plan.
- Provider documentation must cover SDK distribution across many unrelated publishers/games, native authentication, permitted UI, quota ownership and commercial use. One app's approval does not automatically cover every game embedding the SDK.
- The game selects bounded, read-only state. Context is automatic in the default player flow; no sharing toggle or JSON review is required. Closing chat stops capture. Failed or invalid capture must not send stale state. A future context-disable feature is deferred. Screenshots are not the primary representation.
- Tokens and transcripts are not exposed through the default game-facing API. Document the limits of in-process isolation; do not equate it with protection against a malicious host inspecting memory. A deliberate custom-UI mode must disclose transcript access.
- Features stay provider-neutral. Provider-specific behavior, evidence and restrictions belong in separate adapter documentation. Engine-specific bindings share the same public behavior and data contract.
- Model choices come from provider capabilities or supported defaults, not bundled model names. Missing entitlement or platform support produces an honest unavailable state, not a silent billable fallback.

## What does not count as completion

Opening a provider website, sending the player to an external assistant, running an offline fixture, or compiling a source plugin is not a verified personal-account in-game integration. Research candidates, tested fixtures and live integrations must remain clearly distinguished.

The earlier companion/MCP prototype is retained as research evidence, not a required shipping architecture. [Progress](PROGRESS.md) records current implementation and qualification; this brief takes precedence over historical plans.

The **player-installed official CLI mode** now has experimental .NET and Java transport implementations and game showcases. Chat and approved JSON context stay in the game workflow, and funding must remain with the player. See [CLI access research](research/cli-access.md) and [showcases](showcase/README.md). Offline and executable-preflight tests do not establish live account behavior or production approval.
