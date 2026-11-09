# Execution plan

The [product brief](PRODUCT.md) is authoritative: a reusable multi-engine SDK, in-game chat, automatic consented JSON context and no SDK-vendor/game-developer inference billing.

## Current priorities

1. **Official desktop CLI transport:** a player selects an installed client; the game keeps its UI and sends approved structured context. Keep account credentials with the client, validate advertised capabilities, bound processing and never provide developer billing credentials.
2. **Real-game showcases:** use supported modding systems to validate UI, state capture, lifecycle and CLI behavior in actual games. Fixtures and compilation are separate evidence from gameplay and live inference.
3. **Production qualification:** close concrete security/concurrency defects, test the actual signed-in client and supported game versions, then qualify other OSes and distribution channels.
4. **Alternatives:** preserve direct delegated-account research, player-funded aggregators and local/system models. Evaluate their funding and platform fit without replacing the current CLI priority.

Outreach is deferred. Retain existing drafts; do not repeatedly ask the owner to send them or make bespoke approval a prerequisite unless the applicable published rule requires it.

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
| Shared CLI controllers | .NET 6 and Java fake-process/lifecycle checks pass; history bounded in memory | Live client behavior, account funding and managed-policy qualification |
| Stardew Valley / SMAPI | Source and project wiring ready; restore succeeded | Compile against owned game's assemblies, then load/UI/gameplay tests |
| Terraria / tModLoader | Official-reference compile and headless `.tmod` packaging pass | Load packaged mod in owned game and test lifecycle/UI |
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
