# Product brief

This is a reusable AI chat plugin/SDK for independent game developers, not a particular game. Unity is the first engine integration; Godot, Unreal Engine and other engines are part of the same product. Distribution through an engine marketplace is a delivery channel, not the product's scope.

## Required player experience

1. The player opens chat from inside a game.
2. They connect their own eligible AI provider account. Provider-approved authentication must return to the game; an external website or assistant app is not the chat experience we are building.
3. They chat inside the game, using their own provider entitlement. Neither the SDK vendor nor the game developer funds inference.
4. After the player enables context sharing, the game automatically supplies selected structured JSON state and developer guidance while chat is open. No screenshot, OCR or MCP server is required.
5. They can switch supported providers, stop a reply, clear chat, disconnect and revoke context sharing.

## Product boundaries

- No required companion executable, user-installed helper, developer-operated relay, shared billable key or manually entered user API key.
- A provider-designated **public, non-billable application/client identifier** may ship with a game for attribution. It must not grant billing, administrative or confidential-client privileges. A private app secret is not made safe merely by calling it an attribution key.
- OAuth can issue a user credential internally. The decisive questions are whose entitlement it authorizes, who can incur charges, and whether the provider permits this distributed SDK use.
- Prefer direct personal-provider integration. An intermediary or aggregator is not a default workaround; evaluate it separately, including whether it requires a new account or credits rather than the player's existing provider plan.
- Provider documentation must cover SDK distribution across many unrelated publishers/games, native authentication, permitted UI, quota ownership and commercial use. One app's approval does not automatically cover every game embedding the SDK.
- The game selects bounded, read-only JSON fields. Context sharing is explicit, updates are automatic within the approved scope, and closing/revoking chat stops updates. Scope expansion requires fresh consent. Screenshots are not the primary representation.
- Tokens and transcripts are not exposed through the default game-facing API. Document the limits of in-process isolation; do not equate it with protection against a malicious host inspecting memory. A deliberate custom-UI mode must disclose transcript access.
- Features stay provider-neutral. Provider-specific behavior, evidence and restrictions belong in separate adapter documentation. Engine-specific bindings share the same public behavior and data contract.
- Model choices come from provider capabilities or supported defaults, not bundled model names. Missing entitlement or platform support produces an honest unavailable state, not a silent billable fallback.

## What does not count as completion

Opening a provider website, sending the player to an external assistant, running an offline fixture, or compiling a source plugin is not a verified personal-account in-game integration. Research candidates, tested fixtures and live integrations must remain clearly distinguished.

The earlier companion/MCP prototype is retained as research evidence, not a required shipping architecture. [Progress](PROGRESS.md) records current implementation and qualification; this brief takes precedence over historical plans.

The owner also requested research into an **optional desktop mode using a player-installed official CLI**. This is an explicit additional option, not a reversal of the no-required-helper baseline. Chat and approved JSON context must remain in the game workflow, and funding remains with the player. See [CLI access research](research/cli-access.md); it is not enabled or approved for distribution yet.
