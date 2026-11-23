# Provider research framework

Assess an **access route and deployment**, not a provider name in isolation. Retain unusable and restricted routes: their limitations and the changes that would reopen them are valuable findings. This research supports applications using their users' own AI entitlements without developer-funded inference.

## Review before installing or implementing

Start with the decision the evidence must change: the intended user journey, workload and deployment, the competing routes, and the smallest unanswered question. Research documentation before proposing UI, an adapter or an owner test; state what would justify that next action and what it cannot establish. Reuse an existing finding unless changed evidence or scope warrants reopening it.

Before a negative provider-wide conclusion, check relevant route families separately: direct account inference, official client/SDK, host model API, intermediary/user-credit service and local execution. Not every family applies; record those checked, excluded or still unsearched. A missing consumer API does not rule out an official client, and an available coding client does not establish general-chat permission.

| Dimension | Required finding |
| --- | --- |
| Product and route | Exact consumer/coding/enterprise product; direct account API, official CLI/SDK, host API, aggregator, local model or private mechanism; documented version |
| Entitlement and payer | Included subscription usage, free allowance, separate credits, trial or own hardware; user vs organization/developer billing; shared quota, overage, auto top-up and fallback routing |
| Permission | Applicable terms/policy and workload: general chat, coding-only, hosting an unmodified client, third-party OAuth, commercial use and approval requirements |
| Deployment | Personal local, open-source, private/free, paid, remote/self-hosted, and reusable SDK across unrelated publishers; one approval does not transfer automatically |
| Authentication | App registration/public client ID vs secret, identity vs inference consent, account/workspace identity, callback, credential ownership/protection, refresh/revocation and multiple accounts |
| Runtime | Actual OS/architecture, native vs WSL/emulation, required client/host, browser/mobile restrictions, installation/update and binary/SDK/model licensing |
| Chat contract | Bounded context/history, model discovery/defaults, assistant-only extraction, rich/plain/JSON, streamed completion, errors, cancellation and explicit retry |
| Tools and privacy | Tool/hook execution and inherited configuration; file/account access; retention, training, telemetry, sandbox and supply-chain boundaries |
| Evidence | Documented vs inspected vs offline/native/live observation; review/effective date, version/target, test scope, contradictions and unknowns |

Use explicit **unknowns** with their consequences and next check. Completeness means considering each relevant dimension, not inventing an answer where documentation is missing. Put sources beside material claims and label conclusions drawn from them as **inference**.

## Scoped verdicts

- **Candidate:** an official route appears compatible with a named deployment; qualification remains.
- **Conditional:** fit depends on stated account, workload, host, licensing or approval conditions.
- **Blocked:** a published restriction conflicts with the assessed use. Preserve its scope and the authorization/change needed to reopen it.
- **Mismatch:** an available route supplies a different entitlement or violates a product constraint, such as developer billing or manual keys. It can remain useful for other projects.
- **Unverified:** no sufficient public route or permission was established. This is not proof that every integration is prohibited or impossible.

Track technical evidence separately: **docs only**, **inspected**, **offline tested**, **native tested**, **live observed**. A blocked route can be live observed. No aggregate score overrides a funding or permission blocker; a successful reply is not production qualification.

## Edge cases that change the verdict

1. **Separate source, price and hosting.** Open/closed source, free/paid distribution and local/remote execution are different axes. Do not simplify ChatGPT's local personal-project eligibility to “OSS only.” Evaluate the embedding host as well as the library.
2. **Separate protocol from funding.** An approved API can consume the user's subscription. A consumer subscription may exclude developer API usage. An aggregator can charge its own points/workspace instead of the original model provider's plan. A key issued internally by approved OAuth differs from asking users to paste billable keys.
3. **Separate client licensing from service permission.** Hosting an unmodified official binary may be allowed while cloning its login or extracting tokens is prohibited. Coding-plan endpoints and compatible tools do not establish permission for general product inference. Open-source gateway code is not a permission grant.
4. **Identify all fallback costs.** Included quota can spill into credits, top-up, organization billing or another model/provider. Determine whether those paths can be disabled and who ultimately pays. Promotions and free allowances are not permanent entitlement.
5. **Distinguish identity from authority.** Signed-in users may decline inference permission or select a different workspace under the same email. Handle expiry/revocation, concurrent rotating refresh, quota exhaustion and account switches independently. Reusing an active connection should not force OAuth again.
   A public catalog or health endpoint is not proof of authentication, entitlement or available budget. Missing/null model prices need an explicit provider interpretation; they do not necessarily mean free inference.
6. **Do not confuse partial output with success.** HTTP success, CLI exit or streamed text can precede a terminal error. Bound raw and extracted output; preserve intentional JSON/code. Cancellation does not prove provider-side termination or billing reversal.
7. **Test effective isolation.** Denied tool callbacks do not necessarily stop startup hooks. Read-only/ask modes can read private files. Inherited configuration, plugins and telemetry require evidence, not assumptions based on a mode name.
8. **Qualify the actual user and host.** Region, age, workspace policy, plan and version can affect availability. A browser UI, ARM64 VM or WSL result does not qualify native Windows x64, mobile or console execution. Consumer privacy settings may not apply to a coding/API route.
9. **Establish who controls model choice.** A website's default bot, a provider router and an API default are different. Verify whether model can be omitted, an account preference is exposed, or a stable bot/agent identifier can hold provider-side configuration. Check public/private access, edit propagation, tool/context behavior and catalog completeness; do not assume a public catalog includes every callable custom bot.

## Evidence and upkeep

Use primary documentation, terms and official repositories. For each verdict-changing claim, retain a compact provenance record: source link and specific section, review/effective date, applicable version or pinned commit when available, brief supporting text, and relevant counterevidence or source conflict. State when a version/effective date is unavailable rather than inventing one. Record exact test revisions separately; a passing test cannot fill a permission or funding evidence gap. Preserve historical technical successes alongside later restrictions rather than rewriting one as the other.

For a negative search result, record the bounded scope: products/routes and official documentation, terms or repositories checked, date, relevant search terms when useful, inaccessible sources and remaining gaps. Conclude only that no suitable route was established within that scope. Name the next obtainable evidence and how it would change the decision; do not send the owner to an install or paid account to answer a documentation question.

Each dossier follows the [provider template](../providers/TEMPLATE.md), ends with a concrete next check and **reopen trigger**, and is linked from the [catalog](../providers/README.md). Older research reports link forward to current dossiers. Avoid duplicating an entire dossier in comparisons.

Recheck permission, eligibility and billing before an install recommendation, release, new deployment/region/plan or authentication change. During active evaluation, review volatile claims at least every 30 days; changed terms, client versions, quotas/fallbacks or contradictory reports trigger earlier review. This is a review policy, not a claim that an automation runs. A stale note stays useful history but cannot support a release decision.

## Selecting an owner test

Prioritize the next decision, not a long installation list. Explain what an install/account will prove, what policy questions it cannot resolve, whether an existing account suffices and whether payment is required. Prefer existing entitlements and documented no-card enrollment. Do not purchase a plan just to investigate permission.

Install only when it unlocks a concrete test and no applicable restriction makes that test pointless. Verify official provenance/version. Do not import credentials, enable paid fallback or send inference merely to check installation. Keep blocked routes documented without recommending workarounds. Once implementation is justified, apply the [onboarding gate](../spec/provider-onboarding.md) and shared [response contract](../spec/content.md).
