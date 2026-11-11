# Claude Code: optional desktop CLI research

Reviewed: 2026-11-10. **Verdict: Conditional unmodified official-binary hosting; no live qualification.** Technical evidence: **docs only; see linked route evidence**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | Each user authenticates and pays under their own Claude subscription/API/cloud agreement. Host must not intermediate payment or usage. API options must remain available in the unmodified binary. |
| Deployment/workload | Official hosting policy covers products/services under Commercial Terms, including hosted platforms, subject to conditions; it does not distinguish OSS/private-free/paid as automatic exemptions. General noncoding chat and reusable downstream SDK coverage remain unresolved. Third-party Claude.ai OAuth remains prohibited separately. |
| Primary permission source | [Legal: hosting and authentication](https://code.claude.com/docs/en/legal-and-compliance); reviewed today, not a legal approval. |

## Integration and constraints

Desktop macOS/Windows/Linux documented; no mobile/browser/console qualification. Stream-json, models, persistence, cancellation and built-in/MCP tool controls below remain untested. Consumer privacy/retention follows selected account settings; hooks/settings can execute independently of denied model tools. For any new adapter use the [onboarding gate](../spec/provider-onboarding.md) and [shared normalization/plain fallback](../spec/content.md); runtime availability does not establish permission.

## Evidence and next check

- **Next check:** Resolve preserving built-in authentication while enforcing selected user subscription and no developer fallback, plus workload scope.
- **Reopen trigger:** Provider clarification and an eligible owner account permit a narrowly scoped isolation/auth test.
- **Owner action:** No new installation or purchase recommended until those questions are resolved. Login tests would not establish hosting permission.

## Retained route details and evidence

**Conditional candidate, not a verified integration.** Anthropic explicitly permits products to run the unmodified Claude Code binary under its Commercial Terms, with each user authenticating and paying under their own agreement. The host must not remove, disable or restrict any built-in authentication method, including API keys. Separately, third-party products may not use Claude.ai OAuth tokens. Ask Anthropic whether this permission covers general in-game chat, automatic game JSON, and a reusable SDK distributed by many unrelated publishers. [Legal terms](https://code.claude.com/docs/en/legal-and-compliance)

- **Experience:** The player separately installs and signs in to the official CLI; the game launches it and renders responses in-game. The Claude Desktop app is a distinct interface and its installation alone does not establish an available CLI. This is the user-requested optional desktop path, not a required SDK dependency. Marketplace executable-dependency review still applies.
- **Transport:** [`-p`](https://code.claude.com/docs/en/headless) accepts prompts or stdin; `--input-format stream-json`, `--output-format stream-json`, `--verbose`, `--include-partial-messages` and `--resume` support structured turns, streaming and continuity. Send bounded approved JSON as prompt content after consent; stop/revoke must cancel the process and suppress stale events. Cancellation and clearing persisted sessions require verification.
- **Safety:** [`--tools ""`](https://code.claude.com/docs/en/cli-reference) disables built-in tools, but not MCP tools; use `--disallowedTools "mcp__*"` as well. User/project settings, plugins, hooks and MCP startup remain risks even when model tool calls are denied. Isolate the working directory and verify all loaded configuration and side effects before use; no blanket isolation claim is established. Never copy provider credentials.
- **Account and platforms:** The user chooses their own subscription or other built-in method; do not supply vendor/developer credentials or silently fall back to billable inference. Because auth methods cannot be restricted, a no-API-billing guarantee needs explicit provider clarification and reliable fail-closed design. CLI supports [macOS, Windows and Linux](https://code.claude.com/docs/en/setup) under documented requirements, not mobile, web or consoles. Subscription limits and eligibility apply.
- **Privacy:** Approved context and chat leave the device for Anthropic; CLI session history and settings may persist locally. Disclose provider data handling and the game's ability to see chat; review the user's applicable [data usage settings](https://code.claude.com/docs/en/data-usage). No live sign-in, inference or account test was performed.

## Local readiness

AI-front’s subscription setup requires an existing Claude Pro, Max, Ultra, Team or Enterprise account with Claude Code access. A free Claude account is not eligible; choose another provider if you lack access. The [official plan comparison](https://claude.com/pricing) lists Claude Code under paid plans. Installing the CLI or signing in to Claude Desktop does not add that entitlement.

Install the official CLI separately and sign in with `claude auth login` in a terminal. Claude Desktop sign-in alone does not establish CLI sign-in. When `claude` is not on PATH, invoke the player-selected executable by absolute path. Run `dotnet run --project transports/dotnet/Diagnostics -- /absolute/path/to/claude` from the repository to check the installed binary and its reported login state without an inference request. The diagnostic uses the transport's sanitized environment and outputs only a login boolean and a whitelisted authentication mode, not account details. A logged-in result does not establish subscription eligibility or the actual funding source. The CLI may use stored configuration and built-in authentication methods; stripping API and cloud environment variables does not prove that vendor or developer funding is impossible. Do not distribute or perform live inference until funding, effective isolation and distribution permission are resolved.
