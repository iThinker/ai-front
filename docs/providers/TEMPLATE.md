# Provider / product

Reviewed: YYYY-MM-DD. Scope: exact product/route. Verdict: candidate / conditional / blocked / mismatch / unverified. Evidence: docs only / inspected / offline / native / live observed. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Route | User entitlement and payer | Deployment/workload permission | Verdict and evidence |
| --- | --- | --- | --- |
| Account API / official client / host API / developer API / other | Included plan vs credits; user/org/developer; fallback | Personal local, OSS, private/free, paid, hosted, downstream SDK; unknowns explicit | Scoped decision, dated source and actual test scope |

State where a public consumer-subscription route was sought if none was found. Missing documentation is not a universal prohibition.

## Integration and constraints

| Area | Finding / limitation / unknown |
| --- | --- |
| Authentication | Registration, consent, credential owner/storage, reconnect/revoke and account/workspace isolation; no secrets here |
| Runtime and distribution | OS/architecture, dependencies, native vs WSL, installation/update and binary/SDK/model licenses; source license is not service permission |
| Chat and capabilities | Context/history; API vs website model defaults, provider-managed bot/agent and visibility/edit semantics, or explicit catalog selection; assistant extraction, rich/plain/JSON, streaming/terminals, cancellation/errors; unsupported features |
| Quota and billing | Shared quota, free/trial eligibility, overage/top-up/routing and enforcement of zero developer liability |
| Tools and privacy | Tools/hooks/config isolation; retention/training/telemetry; sensitive account/file access; evidence or unknown |

## Evidence and next check

Link official sources near claims with reviewed/effective dates when available. Distinguish fact, inference and unknown. Preserve existing offline/native/live evidence and versions; avoid repeated generic checklists. Link the [onboarding gate](../spec/provider-onboarding.md) when implementation is relevant.

- **Next check:** concrete question and method; an install/login only when it helps.
- **Reopen trigger:** the change or approval that would alter a blocked/mismatched/unknown verdict.
- **Owner action:** none / existing account / install / free registration / paid plan required (do not purchase). State what testing can and cannot prove.
