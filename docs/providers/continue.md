# Continue CLI and platform

Reviewed: 2026-11-10. Verdict: **unverified** personal subscription route; **mismatch** when dependent on manually entered provider keys. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Verdict |
| --- | --- | --- |
| `cn login` / configured assistant | Continue user or workspace configuration | Unverified: login supplies configuration, not proof of included consumer inference |
| Continue model credits/subscription | Continue customer pays | Separate intermediary entitlement; billing/account isolation unresolved |
| Provider key / CI Continue key | Key owner pays | Manual-key setup mismatches intended onboarding |
| Local model configuration | User's hardware | Separate local-model option, not subscription qualification |

[Quickstart](https://docs.continue.dev/cli/quickstart) documents browser login and a separate CI-key route. No public delegated route spending an arbitrary provider's consumer plan was established. Do not equate signing in to Continue with authorizing ChatGPT/Claude subscription usage.

## Integration and constraints

[Headless mode](https://docs.continue.dev/cli/headless-mode) accepts piped context, JSON output and resume. Tools requiring approval are excluded headlessly, but previously allowed tools remain a concern. [Permissions](https://docs.continue.dev/cli/tool-permissions) include explicit exclusions and persisted approvals; read-only mode retains reads. Configured assistants, MCP and inherited rules need isolation. Native Windows/architecture support, pinned CLI version, updater and credential protection/refresh/revocation are untested.

Model configuration is discoverable through the assistant/configuration, not a bundled universal default. Any adapter needs bounded history/context, assistant extraction, terminal status/error and cancellation fixtures plus shared rich/plain/intentional-JSON handling under the [onboarding gate](../spec/provider-onboarding.md). JSON output alone does not provide that contract.

[Terms](https://continue.dev/terms-conditions/) (modified 2025-10-13) distinguish credits, recurring subscriptions and optional auto-top-up, with customer/organization responsibility and account-sharing restrictions. Selected account/workspace identity and disabled top-up must be established. Open-source client licensing does not grant cloud inference rights. Personal local, OSS redistribution, private/free integration, paid distribution, remote hosting and downstream SDK use need separate service and dependency-license decisions; none is approved here. Retention/training/telemetry for the selected model/backend remain unknown and may differ from local configuration.

- **Next check:** inspect account model configuration and supported authentication to identify an actual included personal entitlement before installing.
- **Reopen trigger:** documented no-secret account route with identified payer, allowed general workload and enforceable billing/tool boundary.
- **Owner action:** none. Free registration is not currently a meaningful inference-entitlement test; no purchase or key fallback.
