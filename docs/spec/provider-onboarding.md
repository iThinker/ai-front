# Onboarding a provider

Registering a provider is a qualification task, not just adding a button. Keep its adapter and [provider guide](../providers/README.md) separate from other providers. Reuse the controller and content pipeline so every frontend receives the same portable semantics.

First apply the [research framework](../research/provider-framework.md) and preserve the route's verdict, limitations and reopen trigger even if implementation is unsuitable. This conformance gate is for a justified adapter; a provider can be valuable research without an adapter or an install recommendation. Check terms and payer before engineering effort, and distinguish local personal/OSS access from free/private, paid, hosted and unrelated downstream deployments.

## Required decisions

1. **Access and funding:** identify the approved user-account route, entitlement, quotas, supported distribution scope and who can incur charges. Record technical success, billing ownership and permitted deployment separately, including local/open-source versus paid, hosted and downstream multi-publisher use. Explicit provider restrictions block release until an applicable authorized route is established; an open-source client's working implementation does not supply that authorization. Never add a shared billable key or silent API fallback.
2. **Execution target:** state supported OS/architecture/shell combinations using the [platform contract](platforms.md). Supply inline install/sign-in/location guidance and supported defaults for each target. Record unknown targets explicitly.
3. **Transport mapping:** identify the assistant-visible fields, content format, streaming deltas, final suffix/full-message semantics and terminal/error events. Exclude reasoning, tools, diagnostics and credentials. A silent stdout CLI needs separate evidence that its output contains only the answer.
4. **Normalization:** route all assistant content through the [shared response contract](content.md). Declare explicit structured/plain content when it must be preserved. Add a narrow documented rule with fixtures if a new envelope genuinely needs extraction; do not add provider-name branches to frontend widgets.
5. **Lifecycle and recovery:** bound input/output/time, cancel only the owned request, reject late events, handle setup/auth/quota/unavailable failures safely and verify retry does not duplicate a user turn.
6. **Capabilities:** advertise only working behavior. Attachments, model customization, native authentication and richer formats need end-to-end evidence; unavailable options stay hidden or explained.
7. **Model ownership:** establish whether inference follows a provider/account default, a separately configured bot/agent, or an explicit model. Verify public/private visibility restrictions, omitted-model semantics, metadata scope and whether provider-side edits affect subsequent requests. A website preference or router named Assistant is not evidence of account-default synchronization. Follow [selection guidance](contracts.md#who-manages-model-choice); explicit catalogs over five choices require search, and supported optional metadata should aid selection.

## Conformance gate

These checks are required before calling an adapter supported. Use synthetic offline fixtures by default; shared normalization tests cover provider-neutral behavior, while each transport needs its own raw-event mapping fixtures.

| Area | Minimum cases |
| --- | --- |
| Wire extraction | Assistant-only answer; protocol metadata; reasoning/tool events; malformed or unknown events; missing/duplicate terminal event; stderr/nonzero exit |
| Content | Plain sentence; emphasis/headings/lists; code; safe link; table/math fallback; observed response wrapper; arbitrary JSON; explicit JSON preservation; literal markup/unsafe link/image |
| Streaming | Split text/JSON prefixes; streamed plus final result without duplication; format consistency; bounded buffered output; cancellation and late events |
| Error recovery | Typed auth/model/quota/network categories reach the shared view; unknown/raw provider details remain hidden; explicit recovery preserves the question and never automatically retries; chat errors/Retry hide during Settings/setup and return with Chat; genuine operation errors stay visible on their own screen |
| Context/history | Fresh bounded context, normalized completed history, no failed partial turn, explicit response preference retained on retry |
| Setup/platform | Missing client; detected versus suggested location; saved/custom path; `~`, spaces and apostrophes; sign-out/unknown auth; unsupported OS/architecture |
| Direct account authorization | PKCE/state/nonce and signature validation; denied consent; identity without inference permission; expired/revoked credentials; single-use callback; cancel/close/replacement races; atomic refresh rotation; safe disconnect; no credentials in frontend state, URLs forwarded to the app, or logs |
| Model catalog | Required selection gates Send; five/six search boundary; name/ID/publisher matching; clear/no-results and keyboard/composition; selection/draft preservation; removed-model recovery on reload; unavailable/empty catalog; same-model preservation and changed-model reset; escaped/bounded optional metadata; missing prices never treated as free; public catalog distinguished from account entitlement |
| UI fallback | Same answer usable with formatting disabled; no provider-specific parsing or development controls inside AI-front |
| External links | Setup/help/usage and assistant links dispatch to the native host for keyboard, normal and modified/middle clicks; frontend stays in place; launch failure is visible; unsafe schemes and foreign launch requests are rejected |

Adding a provider to the reference ViewModel automatically applies shared content normalization and produces PlainText. That does **not** automatically decode a new wire protocol or qualify an account/platform. New adapters must supply the mapping evidence above before registration is considered complete.

For browser authorization, exercise the actual host lifetime: launch the user's system browser even from an embedded view, test native-launch failure, stop/restart the local runtime during a pending attempt, and delay status responses across Cancel. Stale UI must not imply a live connection or confirmed cancellation, and old polls must not overwrite newer actions. A successful isolated callback test does not establish a usable browser handoff. Saved setup must lead clearly to chat without another consent flow. Remote hosts need a browser bridge on the user's device.

Apply setup cases to the declared method: a browser-account adapter needs no executable discovery test, but does need native callback and protected-storage evidence on each supported OS. Model choices must come from a provider catalog or documented provider default; a static model copied from an example is not a default contract. Label whether a catalog is public or account-filtered, and handle permission failures without automatically discarding a valid login. Distinguish metadata calls and token refresh from inference, and do not retry inference automatically after an ambiguous network failure.

## Current adapter distinctions

| Adapter | Assistant extraction | Remaining distinction |
| --- | --- | --- |
| Direct ChatGPT sign-in | Responses text/refusal deltas with explicit completed terminal event | App-specific OAuth and protected storage are independent of Codex login; live entitlement and each host's distribution scope need qualification |
| Poe | Responses text/refusal deltas with explicit completed terminal event | Public catalog requires explicit model selection; saved authorization does not establish model access, points or commercial/downstream permission |
| Codex | Completed assistant-message item text | Structured event checks do not establish distribution rights or every account's funding |
| Claude | Text deltas, or successful final result when no deltas were emitted | Client/account eligibility and native platform behavior remain separate |
| Antigravity | Text deltas and successful response, with streamed/final consistency | Unknown authentication and effective tool isolation remain unqualified |
| Copilot | Bounded silent stdout | No separate assistant-channel envelope is exposed by this route; the observed one-field response object is normalized centrally |

Keep version-sensitive details and sources in each provider's guide. Record fixture evidence, actual native installation, live account behavior and distribution qualification separately. Use [the guide template](../providers/TEMPLATE.md) to avoid omitting a decision during the next integration.
