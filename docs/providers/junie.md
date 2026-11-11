# JetBrains Junie CLI / Lite / ACP

Reviewed: 2026-11-10. Verdict: **conditional** personal local/editor investigation; **unverified** general AI-front distribution. Evidence: **docs plus native version/help inspection** (not authenticated or live inference). Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Permission and verdict |
| --- | --- | --- |
| CLI browser account + Lite | Free standing JetBrains-account tier, no card | Conditional local evaluation; no independent general-chat approval |
| CLI account + paid models | User's JetBrains entitlement | Conditional; quota/fallback and plan must be selected explicitly |
| ACP subprocess | Same agent, not a new entitlement | Documented editor integration; cached-account unattended auth unresolved |
| Headless token | Generated Junie token | Documented automation, but manual-token onboarding mismatches AI-front |

[Lite](https://junie.jetbrains.com/docs/junie-lite.html) is available to free accounts without a card, has no fixed published quota, and stops on capacity exhaustion rather than falling back. Its underlying model may change. The [quickstart](https://junie.jetbrains.com/docs/junie-cli-usage.html) documents browser account login and Linux/macOS/Windows; the scoped native macOS ARM64 installation is recorded below; other architectures remain untested.

## Integration and constraints

[ACP](https://junie.jetbrains.com/docs/junie-cli-acp.html) explicitly supports third-party editor clients via local stdio (`junie --acp true`). It does not establish arbitrary noncoding hosts. [Headless instructions](https://junie.jetbrains.com/docs/junie-headless.html) require a generated token; do not infer that ACP consumes cached browser credentials. Noninteractive modes trust project configuration and load hooks, MCP, agents and guidelines without prompting. Full config/startup isolation is a prerequisite, including before any provider request.

Legal selection is material: [Junie EAP terms](https://www.jetbrains.com/legal/docs/terms/jetbrains-junie/) describe an older plugin agreement; [AI EAP terms](https://www.jetbrains.com/legal/docs/terms/jetbrains-ai/jetbrains-ai.pdf) define Third-Party Product as a code editor or similar service, permit use within the accepted product, and restrict resale/distribution absent permission. [GA terms](https://www.jetbrains.com/legal/docs/terms/jetbrains-ai-service/) are separate. Establish the actual CLI build's accepted agreement. OSS, private/free, paid, hosted and unrelated downstream publishers are not qualified by ACP availability.

Model selection is discoverable; markdown is ACP's readable default. Identity isolation, credential protection/revocation, bounded prompts/history, assistant-only extraction, rich/plain normalization, terminal errors and cancellation remain untested. Lite's infrastructure/privacy statement must not be generalized to other models or EAP telemetry.

- **Next check:** Inspect configuration/startup isolation using the installed version, then owner-led free login only if applicable terms permit the scoped editor experiment.
- **Reopen trigger:** approved general-host workload, cached-account ACP and verified startup/tool isolation.
- **Owner action:** optional free JetBrains registration; no card/purchase. Install cannot establish downstream rights.

The scoped [installation investigation](../testing/junie-installation.md) installed signed/notarized macOS ARM64 26.11.1 (4020.7) from the official archive after verifying its published hash. Network-denied version/help checks passed; no account or inference was tested. Native help states noninteractive terminal tools always remain, so full isolation is unresolved.
