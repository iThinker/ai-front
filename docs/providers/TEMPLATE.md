# Provider / product

Reviewed: YYYY-MM-DD. Scope: exact product/route. Verdict: candidate / conditional / blocked / mismatch / unverified. Evidence: docs only / inspected / offline / native / live observed. Follow the [research framework](../research/provider-framework.md).

**Decision:** Intended user journey/workload/deployment, question that changes the next action, and smallest evidence needed. Reuse existing findings; explain any reopened decision.

## Routes and verdict

| Route | User entitlement and payer | Deployment/workload permission | Verdict and evidence |
| --- | --- | --- | --- |
| Account API / official client / host API / developer API / other | Included plan vs credits; user/org/developer; fallback | Personal local, OSS, private/free, paid, hosted, downstream SDK; unknowns explicit | Scoped decision, dated source and actual test scope |

For a negative finding, bound the search: relevant direct account, official client/SDK, host API, intermediary and local route families checked or excluded; specific official surfaces, date, inaccessible sources and unsearched gaps. Missing documentation is not a universal prohibition. Use the framework rather than repeating its checklist here.

## Integration and constraints

| Area | Finding / limitation / unknown |
| --- | --- |
| Authentication | Registration, consent, credential owner/storage, reconnect/revoke and account/workspace isolation; no secrets here |
| Runtime and distribution | OS/architecture, dependencies, native vs WSL, installation/update and binary/SDK/model licenses; source license is not service permission |
| Chat and capabilities | Context/history; API vs website model defaults, provider-managed bot/agent and visibility/edit semantics, or explicit catalog selection; assistant extraction, rich/plain/JSON, streaming/terminals, cancellation/errors; unsupported features |
| Quota and billing | Shared quota, free/trial eligibility, overage/top-up/routing and enforcement of zero developer liability |
| Tools and privacy | Tools/hooks/config isolation; retention/training/telemetry; sensitive account/file access; evidence or unknown |

## Evidence and next check

Keep compact provenance beside verdict-changing claims: official source/section, review/effective date, version or commit when available, brief supporting text and counterevidence/conflicts. Mark unavailable metadata explicitly. Distinguish fact, inference and unknown. Preserve existing offline/native/live evidence and exact revisions; avoid repeated generic checklists. Link the [onboarding gate](../spec/provider-onboarding.md) when implementation is relevant.

- **Next check:** concrete question, obtainable evidence/method and decision it changes; an install/login only when documentation cannot answer it and the scoped test is justified.
- **Reopen trigger:** the change or approval that would alter a blocked/mismatched/unknown verdict.
- **Owner action:** none / existing account / install / free registration / paid plan required (do not purchase). State what testing can and cannot prove.
