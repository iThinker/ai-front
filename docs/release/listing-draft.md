# Listing preparation

Updated 2026-11-27 for the [MIT License](../../LICENSE) selection; technical evidence remains unchanged. These are **local draft descriptions**, superseding the companion-based draft. No price, publisher identity, release version or store submission is selected. The [account checklist](publishing.md) and [Unity eligibility gate](asset-store.md) must be resolved before using this copy in a public listing.

## Unity draft

**Working title:** AI-front — Native Player AI Chat for Unity

Add a native in-game AI chat panel with provider setup, Settings, Send/Stop and explicit retry. Supply a small read-only snapshot of game state; AI-front captures it automatically before each attempt and renders normalized assistant text with a readable plain fallback. Drafts and conversations survive closing and reopening the panel.

The frontend runs inside Unity. Supported installed-client routes use the player's own official provider client and eligible account. They do not require an AI-front companion or separate .NET installation. AI-front and the game developer do not supply a shared inference key.

**Current technical evidence:** Unity 6000.6.8f1 on macOS ARM64, with native Mono and IL2CPP UI, process, clean-import and scoped Codex checks. This is the evidence baseline, not an approved public support promise. Other operating systems, clean-user setup, IME, controller and accessibility qualification remain open. See the [qualification record](../../engines/unity/QUALIFICATION.md).

**Submission hold:** the CLI-dependent edition conflicts with the published executable-dependency rule unless an applicable exception or a qualified alternative route is established. This draft cannot be advertised as Asset Store approved.

## Godot draft

**Working title:** AI-front — Native Player AI Chat for Godot

Add a native Control-based AI frontend to a standard Godot project. The GDScript addon provides provider setup, Settings, message history, waiting/Stop, explicit retry and safe plain-text display. A host callback supplies bounded read-only game context freshly for every attempt; a failed capture blocks the request and preserves the question.

The addon uses Godot's runtime and UI. The current Codex route uses the player's installed official client and existing eligible ChatGPT login. No AI-front executable, .NET installation, browser pane or shared developer inference key is required.

**Current technical evidence:** standard Godot 4.7.2 on macOS ARM64, including clean addon installation, native UI and exported-player checks. Windows ARM64 has headless import/process and scoped live evidence only; windowed input and export are not qualified. See the [engine guide](../../engines/godot/README.md).

**Submission hold:** decide source visibility, review provider downstream permission, finish the exact release-package and license/notice checks and confirm current store rules. The official Asset Store beta currently supports free assets; a paid listing is not prepared.

## Shared disclosures and materials

Provider accounts, client prerequisites, regional/plan eligibility, quotas and service terms apply separately. List only implemented and qualified engine/provider/platform combinations. No bundled inference allowance, universal provider access, complete tool isolation or private-memory boundary against the embedding game is promised. The product pane has no JSON review or sharing gate.

Implementation and documentation were developed with AI assistance, including OpenAI Codex. Use each store's current AI-disclosure fields truthfully. Do not name an unverified model or suggest that a provider endorses this SDK.

Before submission, attach screenshots/video from the exact shipping sample, version/changelog, complete package and license/notices, integration/setup documentation, accurate compatibility table, dependency/account/cost disclosures, support contact and privacy information. Run the applicable store validator against that exact artifact. Unreal and Roblox receive no working-product listing copy until their native/transport gates are resolved.
