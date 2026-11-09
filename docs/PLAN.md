# Execution plan

The [product brief](PRODUCT.md) is authoritative: a reusable multi-engine SDK, in-game chat, automatic bounded game context without player-facing JSON reviews, and no SDK-vendor/game-developer inference billing.

## Current priorities

1. **Official desktop CLI transport:** a player selects an installed client; the game keeps its UI and sends approved structured context. Keep account credentials with the client, validate advertised capabilities, bound processing and never provide developer billing credentials.
2. **Real-game showcases:** use supported modding systems to validate UI, state capture, lifecycle and CLI behavior in actual games. Fixtures and compilation are separate evidence from gameplay and live inference.
3. **Production qualification:** close concrete security/concurrency defects, test the actual signed-in client and supported game versions, then qualify other OSes and distribution channels.
4. **Alternatives:** preserve direct delegated-account research, player-funded aggregators and local/system models. Evaluate their funding and platform fit without replacing the current CLI priority.

Outreach is deferred. Retain existing drafts; do not repeatedly ask the owner to send them or make bespoke approval a prerequisite unless the applicable published rule requires it.

## First proof and distribution path

1. **Terraria on the owner's Mac:** the owner reports Codex chat worked. Reload the simplified full-width chat and check automatic context, waiting feedback and pause/resume during real gameplay. An isolated pause-hook probe passes; it does not replace the world test. Permissions are already enabled; synthesized input still does not reach the SDL game. Do not repeat permission requests or restore JSON-review controls.
2. **Player-funded connections:** five authorized synthetic Codex checks passed, including restored consent and useful gaming advice. Antigravity and Copilot now have experimental adapters, offline fixtures and owner test buttons; their live behavior remains unverified. Claude is secondary because the owner has no subscription. Confirm account/allowance in each provider's own UI; a successful reply alone does not establish funding or effective isolation.
3. **Developer alpha:** fix the observed runtime findings, freeze one tested game/loader/client combination and produce an artifact with checksums and a verification record. Prepare a repository/download distribution after the owner selects licensing and provider distribution conditions are met. Do not label untested Windows/Linux builds as supported.
4. **Reusable Unity integration:** keep Codex as the immediate desktop proof, then qualify Copilot's official SDK as the next adapter. It documents Free-tier usage and an experimental in-process native runtime; its .NET SDK targets .NET Standard 2.0, making a Unity compatibility test worthwhile. Reuse the same consent/session contract. Verify native loading, explicit player OAuth, absence of BYOK/ambient billing fallback, tool denial and platform support before enabling it. Antigravity and Kiro remain additional free CLI candidates. See [current evidence](research/free-cli-options.md).
5. **Marketplace track:** the CLI-dependent edition has a separate distribution problem: Unity's published rules prohibit executable dependencies, including separately downloaded ones. Git/source distribution does not confer Asset Store eligibility. An Asset Store edition needs a qualifying in-process player-funded connection or OS model, or a change/explicit exception to that rule. Preserve the shared UI/context contract across both paths. See [release requirements](release/asset-store.md).

Roblox is a documented future target, not a candidate for this CLI proof: published experiences cannot launch the player's local executable, and server HTTP does not reach that player's localhost. Its AI moderation and account/funding requirements add separate work. See [Roblox feasibility](engines/roblox.md). No additional engine or mod scaffold is needed to answer the current end-to-end question.

## Repository boundaries

- `engines/`: engine bindings and examples; Unity's UPM package and sample now live here with Godot and Unreal.
- `transports/`: reusable .NET and Java client transports and controllers.
- `mods/`: game-specific UI/state adapters using the transports. These examples are not separate products.
- `companion/`: historical research prototype, not a required SDK service.
- `scripts/` and `docs/`: repeatable checks, packaging, product/research and qualification.

## Milestones and acceptance

| Work | Current evidence | Next acceptance |
| --- | --- | --- |
| Consistent engine layout | Unity moved with metadata; sample/UPM/scripts/docs resolve; Unity tests pass | Keep generated caches out of source and package paths stable |
| Shared CLI controllers | .NET 6/8 and Java offline checks; bounded history and scoped consent restoration; five live Codex checks | New-provider live behavior, funding and managed-policy qualification |
| Stardew Valley / SMAPI | Source and project wiring ready; restore succeeded | Compile against owned game's assemblies, then load/UI/gameplay tests |
| Terraria / tModLoader | Official compile/package pass; owner reports earlier Codex chat worked | Latest focus/Enter/scrolling/context/provider and lifecycle acceptance |
| Minecraft / Fabric | Mod JAR builds; controller and fake-CLI checks pass | Owned game test with matching loader/API and private world |
| Engine bindings | Unity EditMode/PlayMode and Godot checks pass; Unreal source checks only | Unreal installation/build; actual device and input/accessibility checks |
| Release | Notices, source export and manual checklists prepared | Provider terms, applicable marketplace rules, owner licensing and release approval |

## Test order

1. Offline state/controller and adversarial fake-process checks.
2. Real executable version/help preflight, with no authentication or inference.
3. Owned game in offline fixture mode, using a fresh test world.
4. Owner-authorized short live CLI turn without personal data, then approved game-state context.
5. Cancellation, context revocation, world exit, provider changes, repeated conversation, errors and clean installs.

Record what ran, exact versions and what remains unverified. Do not re-run unrelated checks or inflate a compile pass into gameplay qualification. See [showcases](showcase/README.md), [manual checklist](showcase/manual-testing.md) and [progress](PROGRESS.md).
