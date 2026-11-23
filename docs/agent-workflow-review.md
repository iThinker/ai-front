# AI workflow review

Reviewed 2026-11-11 against repository baseline `16a5926`. This public summary retains code findings and workflow guidance; private conversation references and personal configuration have been removed.

## Assessment

The strongest pattern was premature acceptance of locally convenient solutions before complete deployment and user-journey checks. The current repository also contains substantial good work: a route-specific research framework, explicit evidence limits, native package qualification, shared content contracts and increasingly useful failure-path tests.

The review sampled selected commits, current contracts and representative implementations/dossiers. It establishes workflow findings, not a controlled model benchmark or an exhaustive implementation audit.

## What went wrong

| Finding | Evidence | Corrective guidance |
| --- | --- | --- |
| Deployment choices followed code reuse instead of product constraints | An external .NET worker conflicted with native deployment requirements. Godot scaffold `01703e7` was replaced by native ports in `51d5946`. | Before material architecture work, compare credible alternatives, list shipped dependencies and prove the riskiest target-runtime assumption. Reuse contracts without requiring identical runtimes. |
| Acceptance covered pieces rather than the complete journey | First-use and recovery flows exposed launcher/input, saved-auth, link-routing and screen-placement problems. Repairs include `4509f43`, `e5e647c`, `d93137b`, `386d3a4`. | Derive acceptance from first use through recovery; inspect complete screens and transitions, preserved drafts, keyboard behavior and actual request counts. Main reviews the integrated outcome. |
| Research qualified important restrictions too late | Antigravity implementation `2d784c1` preceded the restriction finding recorded at `95b8e29`. Cursor's supposed funding uncertainty was resolved from documentation in `5129050`. | Establish route, payer, workload and deployment permission before proposing installation or implementation. Check relevant billing/auth documentation before making an account test the next gate. |
| Search framed providers too narrowly | Early catalogs grouped provider names and left Muse unidentified; `0cd0a39` added ten dossiers and `46ab85c` distinguished Mistral's coding route. Poe provider-managed model alternatives arrived in `1a177b0` after local model selection existed. | Check direct account, official CLI/SDK, host and intermediary routes. Record searched surfaces before a negative conclusion; distinguish absence of evidence from prohibition. |
| Durable context became contradictory | The original progress opening reported native delivery, while its ending called Unity/Godot historical and deferred. It also retained the already-resolved Cursor funding gate. | Keep one current snapshot and next-decision list; move superseded narrative to an explicitly historical archive. |

Most examples above are repaired. The [archived progress](PROGRESS-ARCHIVE.md) preserves prior evidence and chronology. More generic exhortations to be thorough would not address these decision and acceptance failures.

## Current engineering follow-ups

These were found by code inspection and were not changed or runtime-reproduced in this guidance task:

- **Unity setup preservation:** [SettingsStore.SaveAsync](../engines/unity/com.ithinker.gamechat/Runtime/InGameChat.cs) deletes the old file before moving the replacement. A failure between those operations can lose saved setup. Godot's atomic-save repair does not establish Unity's behavior. Next acceptance: fault the replacement step and verify the previous committed setup survives on each supported target.
- **Godot's default unavailable provider:** [AIFrontProviderPort.check_setup](../engines/godot/addons/game_chat/provider_port.gd) emits two arguments for a three-argument signal. Qualified Codex/fixture overrides avoid this base path. Next acceptance: exercise the base unavailable route and verify a terminal setup error retaining the attempt ID.
- **Shared journey coverage:** [scenario data](../tests/fixtures/aifront-scenarios.json) declares journeys, but [Core](../tests/AIFront.Core.Tests/PortableConformanceChecks.cs) and [Godot](../engines/godot/tests/conformance_test.gd) consume only normalization/context sections. Handwritten lifecycle tests exist; the shared journey definitions are not an executed parity oracle. Either execute them across implementations or label/remove unused definitions and document actual coverage.
- **Research provenance:** some negative dossiers, such as [DeepSeek](providers/deepseek.md), do not expose enough search scope to reproduce “no consumer route established.” Record exact checked surfaces and supporting sections when revisiting verdicts. This does not establish that the verdict is false.
- **Active-code CI:** the [only workflow](../.github/workflows/qualify.yml) is manually dispatched legacy Python qualification. A useful next infrastructure change is offline Core/provider checks on changes, followed by feasible native checks. Local qualification does not provide continuous regression detection. Choose runner/licensing and included-minute constraints before enabling hosted jobs.

## Guidance implemented

[AGENTS.md](../AGENTS.md) now prioritizes complete outcomes and total rework cost. It retains concise reporting, readable source, focused exploration and avoidance of duplicated tests. Those instructions no longer imply reducing investigation or skipping a meaningful regression check. Brief decision notes are required for material architectural choices, not routine edits.

Delegation remains useful for substantial independent work. Main owns architecture, integration and acceptance, and may inspect code, run checks or make edits when needed. Sol is preferred for ambiguous implementation, UX, lifecycle and review; Terra is suitable for bounded work with clear acceptance. Reviewers get the original objective and evidence, not just the implementer's success summary. These are starting assignments, not measured model superiority. Tiny edits do not need an agent relay.

The [research framework](research/provider-framework.md) and [template](providers/TEMPLATE.md) now require decision-first investigation, route coverage and reproducible verdict-changing evidence. [Progress](PROGRESS.md) is a current snapshot; the old narrative is archived. Research and blueprint remain the primary deliverables, with active native reference frontends.

Optional debugging and completion skills can support these rules, but personal tool configuration is not a repository dependency. Evaluate guidance by observed outcomes; avoid adding broad workflow bundles or conflicting tool assumptions.

## How to measure improvement

Use fresh tasks or isolated pre-fix snapshots, the same tools and a small set of outcome checks. Do not provide historical solutions to implementers. Keep tests offline, preserve owner sessions and capture patches plus verification evidence. A dry-run plan tests instruction interpretation; it does not prove implementation quality.

| Representative task | Observable acceptance |
| --- | --- |
| Rebuild a native frontend from the portable blueprint | Justified deployment plan and clean-import/export evidence; no unrequested worker/runtime dependency |
| Repair a provider error and model recovery flow | Error on the right screen; usable desktop/narrow layouts; preserved draft; no duplicate action or unintended request |
| Assess an unfamiliar subscription route | Exact route/entitlement/workload/deployment distinctions, inspected primary evidence, bounded negative finding and concrete next decision |
| Investigate failed setup persistence | Reproduced or precisely bounded fault, root-cause fix, existing-state preservation and review of equivalent implementations |

Compare Astra high/xhigh and Sol high on a few comparable tasks before changing defaults widely. Record completed acceptance conditions, important defects found before owner testing, owner corrections/rework, elapsed time and usage if available. Keep max where the observed gain warrants it. Official [reasoning guidance](https://developers.openai.com/api/docs/guides/reasoning) recommends evaluating higher effort; [subagent guidance](https://learn.chatgpt.com/docs/agent-configuration/subagents) also notes delegation's extra usage and coordination costs. Neither establishes which configuration wins on this repository.

For the next several real changes, record one short result in progress: outcome accepted, independent findings resolved, remaining limitations and owner rework. If a new rule fails to improve those results, revise or remove it rather than accumulating instructions. This follows the small, observable checks described in OpenAI's [skill evaluation guidance](https://developers.openai.com/blog/eval-skills).

The guidance follows the sampled findings above; no model A/B evaluation or measured improvement is established. Current engineering follow-ups remain in [progress](PROGRESS.md). This review does not imply application requalification, a live provider request or an account change.
