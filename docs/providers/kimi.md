# Kimi membership, Code and API

Reviewed: 2026-11-10. Verdict: **blocked** for repackaging Kimi Code as a commercial inference service; **unverified** personal general-host chat; **mismatch** manual-key API onboarding. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Verdict |
| --- | --- | --- |
| Official Kimi Code login | User membership, shared Code quota | Real account-backed route for interactive programming; arbitrary AI-front workload unresolved |
| Code subscription key | User membership, not necessarily separate API billing | Can fit payer ownership but fails manual-key onboarding and does not remove workload limits |
| General Kimi Platform API | Separate platform balance/customer | Product integration route, not included consumer membership |

[Code overview](https://www.kimi.com/en/help/kimi-code/membership-guide) documents CLI/extension account login, third-party programming-tool keys, model tiers and directs own-product integrations to Kimi Platform. [Community guidelines](https://www.kimi.com/en/help/kimi-code/community-guidelines) limit subscriptions to personal interactive use, prohibit reselling capabilities as a service and prohibit noninteractive batch automation. A user-triggered frontend is not automatically batch automation, but neither does interactivity establish permission to distribute it. Personal local general chat remains unverified; OSS/private/free, paid, remote and downstream SDK rights are distinct. Commercial service repackaging conflicts with the published rule.

## Integration and constraints

The official documentation includes CLI, ACP and server interfaces; protocol availability is not service authorization. Preserve client identity; spoofing is expressly discouraged. Credential ownership/storage, refresh/revocation, saved accounts, runtime architectures and exact CLI version require inspection before installing. Do not import another client's credentials.

[Membership benefits](https://www.kimi.com/code/docs/en/kimi-code/membership.html) describe shared quota and **Extra Usage** that can seamlessly spend a separate balance after limits. Disable and verify this path before any authorized inference. Current models/context limits depend on tier; discover capabilities rather than hard-code names.

Tools include file edits, commands, browser/MCP/plugins/hooks; an isolation boundary is unproven. Retention/training/telemetry and region/account eligibility remain selected-route unknowns. Bounded host context/history, assistant extraction, terminal failures, cancellation and rich/plain/JSON require [onboarding](../spec/provider-onboarding.md) evidence, not just successful protocol compatibility.

- **Next check:** establish whether an approved personal interactive noncoding frontend is available without manual keys; resolve commercial-service boundary before implementation.
- **Reopen trigger:** written permission or published approved general-client route, with fail-closed quota and isolation.
- **Owner action:** none; no paid membership or inference recommended to resolve policy.
