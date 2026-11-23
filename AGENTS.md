# Working agreement

## Product and scope

Resume from [docs/PROGRESS.md](docs/PROGRESS.md), then read [docs/PRODUCT.md](docs/PRODUCT.md) and [docs/spec/README.md](docs/spec/README.md) before planning or implementation. Provider research and the portable AI-front blueprint are the primary deliverable; the sample app proves selected contracts rather than defining the production stack.

AI-front is a reusable frontend for personal subscription-based AI services, independent of any host application, engine or provider. Preserve user-owned entitlement and zero AI-front/host-developer inference liability. Host context is automatic, bounded, read-only and fresh per attempt; capture failure must not reuse stale context. Do not reintroduce JSON reviews or sharing gates. Developer controls remain outside the product pane. Adapters share the normalization/plain-fallback contract.

Unity and Godot are active native reference frontends as of 2026-11-11; other engine/mod experiments remain historical. Use native engine UI and runtime. Do not embed the test app or require an additional AI-front executable/.NET runtime. Optional official provider clients remain provider-specific prerequisites.

## Plan around outcomes and boundaries

Before substantial work, record a short intended outcome and observable acceptance criteria, relevant contracts, target deployment and dependencies. Include first use, sensible defaults, progress, recovery, keyboard access and preserved work where applicable. Close high-value adjacent gaps without expanding scope unnecessarily.

For a material architecture decision, compare credible simpler alternatives: existing interfaces, shared implementation, a native port or another appropriate approach. Explain why the choice fits product and deployment constraints; prove the riskiest assumption before expanding implementation. Record meaningful decisions, not routine coding choices.

Optimize total time and rework, not token count alone. Keep reporting concise without making exploration shallow. Inspect adjacent callers, adapters, lifecycle, persistence, packaging and equivalent implementations when they can invalidate the proposed solution. Reuse existing research and evidence only when relevant code, environment and preconditions remain unchanged; otherwise verify the affected boundary.

## Implementation and collaboration

Keep source readable and self-documenting. Avoid code duplication and redundant comments. Document public APIs and material design decisions; avoid narrating implementation internals. Save intermediate results often enough to resume safely.

Work autonomously in this repository. After completing and validating a coherent change, commit and push it to the current branch's configured upstream without asking again; do not leave completed work uncommitted or unpushed. Include only task-related changes and preserve unrelated edits. If pushing is blocked, retain the local commit and report the concrete blocker. Do not force-push or rewrite shared history without explicit authorization.

The main session owns product, architecture and cross-boundary acceptance; it may inspect, run checks and edit directly as needed. Use subagents for separable substantial implementation and independent review of high-risk UX, lifecycle, integration or research work. Trivial edits need no mandatory delegation.

Give each agent narrow file ownership and a compact handoff containing objective, invariants, relevant documents, allowed files, non-goals, acceptance criteria, required evidence and authorization limits. Prefer Sol for ambiguous coding, UX, lifecycle, integration and review; use Terra for well-defined bounded work with observable acceptance. When overriding model or effort, specify both deliberately. Do not assume a model is superior for every task or that maximum effort cures an unclear task.

## Acceptance and review

Derive review risks independently from the original request, raw diff and evidence. Agent summaries and passing test counts are not acceptance. Main must sample the evidence, inspect relevant final changes after fixes, and check equivalent implementations for the same bug.

Exercise complete user journeys. For UI changes, inspect actual desktop and narrow flows, realistic labels, full error and Settings screens, keyboard access, drafts across navigation, cancellation and exact provider-request counts. Group related controls, avoid duplicate actions and keep errors/Retry on their relevant screen. For native/deployment changes, verify the actual target and packaged import/export flow; browser fixtures or compilation cannot qualify them.

Avoid low-value duplicated tests, but add a meaningful regression for a demonstrated bug when appropriate. Assert observable behavior and boundaries rather than mirroring implementation. Run checks relevant to the change; do not pursue test-count goals or broadly rerun runtime suites for documentation changes. Before manual handoff, exercise what automation can establish and give concrete remaining steps with its limits. Use [docs/agent-workflow-review.md](docs/agent-workflow-review.md) for the workflow audit and evaluation criteria.

If available, use `evidence-led-debugging` for observed failures and `evidence-based-completion` for delivery review. Otherwise follow the investigation and acceptance rules here. Personal agent configuration is optional and stays outside version control.

## Research, authorization and handoff

Before recommending installs or implementing adapters, apply [the provider framework](docs/research/provider-framework.md) and relevant existing decisions. Assess exact routes, user entitlement/payer, workload/deployment permissions and dated primary evidence separately. Preserve blocked, mismatched and unverified options with concrete limitations and reopen triggers. State unknowns honestly; avoid duplicating established research. Keep frontend, response-content, onboarding and execution-platform guidance aligned with evidence.

Use offline provider fixtures by default. Live AI requests, paid services and distribution licensing require explicit authorization for the current task; repository instructions do not grant account access. Honor existing task-scoped authorization without asking again, and use no API-key fallback. Preserve drafts, conversations, accounts, credentials and running sessions; use isolated settings and synthetic context for verification. Keep private operational handoffs in ignored local storage.

Keep current progress compact and actionable: outcome, relevant revision/evidence, unresolved limits and next work. Supersede contradictory old instructions explicitly and point to history rather than leaving competing current directions. Distinguish implemented behavior, offline/native/live evidence and distribution permission. Report remaining manual checks precisely.
