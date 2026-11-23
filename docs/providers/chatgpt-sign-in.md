# Sign in with ChatGPT

Reviewed: 2026-11-22. **Verdict: Conditional for the local reference app; distribution remains scoped.** Technical evidence: **offline/native tested; saved account observed**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | App-specific plan-use consent authorizes the user’s ChatGPT allowance; optional credits remain user-managed. Identity-only OAuth does not authorize inference. |
| Deployment/workload | Local personal projects and OSS eligible; selected private apps conditional. Private/free is not a blanket category. Paid/remote hosts request access, and SDK eligibility does not transfer to downstream hosts. |
| Primary permission source | [Cookbook](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt); reviewed today, not a legal approval. |

## Integration and constraints

Implemented protected OAuth, account-bound model discovery and Responses streaming in the reference app and native macOS Unity/Godot plugins. Unity reuses the compatible managed adapter; Godot uses GDScript and an in-process Keychain bridge. Native direct-account tests use synthetic providers; live inference remains unqualified. Historical Windows reference-app evidence below predates the latest multitarget/persistence changes and needs renewal. Linux/browser/mobile remain unqualified. No tools requested; retention/training and user credits follow account policy, not a promise derived from store:false.

## Evidence and next check

- **Next check:** Qualify real browser consent and a completed direct response for one intended host with task-authorized account access, then broaden native platforms. Refresh/persistence regressions are now fixed and covered offline. Keep usage-limit and denial/revocation checks synthetic rather than deliberately exhausting a real allowance.
- **Reopen trigger:** Changed plan consent/credits policy, new deployment or approved paid/hosted access.
- **Owner action:** Use an eligible account for scoped evaluation; no purchase recommended. A successful response cannot approve distribution.

## Official DevKit comparison — 2026-11-22

The [Sign in with ChatGPT DevKit](https://github.com/openai/sign-in-with-chatgpt-devkit/tree/0a36fefeb913055c8c7a1a29b63d82b96b2e841a) packages the **same direct-account route already implemented here**, not a new inference API or subscription entitlement. Inspected upstream revision: `0a36fefeb913055c8c7a1a29b63d82b96b2e841a`. It adds a local Node.js SDK, React components, design assets and the macOS Paste Perfect example. It is separate from our [Codex CLI route](codex-cli.md).

| Contract | DevKit and existing direct adapter |
| --- | --- |
| Registration | `dynamic_agent_client`, actual app name and issued per-account client ID; host-ID transmission differs below |
| Authorization | Browser PKCE/OIDC, loopback callback, verified identity and separately granted `chatgpt.tokens.use.direct` |
| Models | Account-authorized `GET https://api.openai.com/v1/models` |
| Inference | OAuth bearer token, `POST https://api.openai.com/v1/responses`, message-array input, `store: false`, `stream: true`, required `response.completed` |
| Funding | User-authorized ChatGPT allowance or available user credits; no developer API key or automatic alternate payer |

Sources: current [registration](https://developers.openai.com/siwc/token-sharing-open-source/sign-in), [models/inference](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference), [recovery](https://developers.openai.com/siwc/token-sharing-open-source/errors-and-recovery), upstream [OAuth](https://github.com/openai/sign-in-with-chatgpt-devkit/blob/0a36fefeb913055c8c7a1a29b63d82b96b2e841a/packages/local/src/oauth.ts) and [Responses implementation](https://github.com/openai/sign-in-with-chatgpt-devkit/blob/0a36fefeb913055c8c7a1a29b63d82b96b2e841a/packages/local/src/responses.ts), compared with our [provider service](../../src/AIFront.Providers.ChatGpt/ChatGptProviderService.cs) and [session](../../src/AIFront.Providers.ChatGpt/ChatGptSession.cs). The upstream OpenAI SDK's `apiKey` option receives an OAuth access token; that parameter name does not make this developer-funded API-key access.

Source/documentation drift: DevKit sends its stable host ID only with `sendHostId: true`; pinned [Paste Perfect configuration](https://github.com/openai/sign-in-with-chatgpt-devkit/blob/0a36fefeb913055c8c7a1a29b63d82b96b2e841a/examples/paste-perfect/electron/main.ts#L32) omits that option. Current registration docs require it and the cookbook enables it. Our adapter already sends it. Shared route does not mean identical request construction.

### Code license and service eligibility

The pinned [DevKit license](https://github.com/openai/sign-in-with-chatgpt-devkit/blob/0a36fefeb913055c8c7a1a29b63d82b96b2e841a/LICENSE), sections 1–2, permits noncommercial purposes and excludes development/testing for an intended or reasonably anticipated commercial application, including business use without a current fee. Commercial use of OpenAI's contribution requires a separate written agreement. Section 5 grants no service access or general branding rights. This is materially narrower than assuming any public GitHub code can ship in a paid plugin.

Recommendation: use the documented protocol through our independently authored implementation. Do not vendor, port by copying, or add the DevKit as a runtime dependency for anticipated commercial distribution without the required agreement. This review inspected upstream source but did not install or run it.

Service eligibility remains a separate gate: the [cookbook](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt) describes local personal/OSS projects and requires paid or remotely hosted apps to request access. An OSS plugin does not automatically qualify every embedding game or publisher. The [quickstart](https://developers.openai.com/siwc/quickstart) describes Plus/Pro for the open-source flow; the broader [user guide](https://learn.chatgpt.com/docs/sign-in-with-chatgpt) also lists Go/Business in supported participating apps. That broader listing does not establish their eligibility for this particular dynamic client; confirm the actual account/workspace grant.

### Native plugin implementation

The owner requested native implementation after this comparison. ChatGPT is now the first provider for new configured macOS setups in [Unity](../../engines/unity/com.ithinker.gamechat/README.md) and [Godot](../../engines/godot/README.md). Existing CLI connections remain usable and are never silently migrated. Direct sign-in uses the embedding application's truthful name and stable credential namespace, with no Codex/Node/Electron or additional .NET executable required.

Unity embeds our [provider](../../src/AIFront.Providers.ChatGpt/AIFront.Providers.ChatGpt.csproj) and [credential library](../../src/AIFront.Credentials/AIFront.Credentials.csproj) as .NET Standard 2.1 libraries; the reference app retains .NET 8. Standard Godot owns HTTP/SSE, PKCE/OIDC and account lifecycle in GDScript, with a small [native storage library](../../engines/godot/native/README.md) for Keychain and process locks. This supersedes the earlier CLI-only native recommendation. [Architecture rationale](../spec/decisions.md) compares continued CLI use and Node/Electron embedding.

The comparison's source risks were subsequently investigated and addressed:

- Reproduced cancellation after server rotation losing the replacement token. Refresh now persists independently of caller cancellation; pending identity verification survives restart and signing-key outages. Locally recorded receipt time prevents a checkpoint merely aging during an outage from invalidating the successor. Godot retains this work across scene destruction and holds its vault lease through failed-write recovery, preventing another instance's changes from being overwritten.
- Both implementations verify refreshed identity, subject/client binding and an optional returned nonce, and honor `earliest_refresh_at`. A pending unverified token cannot fund inference. See the [token reference](https://developers.openai.com/siwc/token-sharing-open-source/token-reference) and [OIDC refresh requirements](https://openid.net/specs/openid-connect-core-1_0.html#RefreshTokenResponse).
- Structured eligibility, configuration, quota and temporary-routing errors now receive safe recovery messages, following the [recovery contract](https://developers.openai.com/siwc/token-sharing-open-source/errors-and-recovery). No raw diagnostics, automatic inference retry or alternate billing fallback is introduced.

Current shared evidence: 54 offline ChatGPT cases and Core/CLI checks pass, including explicit reconsent after a declined grant and disabling plan use when refresh explicitly removes scopes. Native engine evidence and packaging limits are maintained in [Unity qualification](../../engines/unity/QUALIFICATION.md) and [Godot's guide](../../engines/godot/README.md). All new native requests were synthetic; earlier live Codex replies do not qualify this direct API route.

### Earlier sample comparison evidence

On macOS ARM64, repository `f835999`: the existing sample built with .NET SDK 8.0.318, zero warnings/errors; all 24 offline ChatGPT protocol cases passed. Three focused browser journeys passed: denied/expired/cancelled sign-in; saved-account reuse/switch/cancel with preserved work; sign-in/disconnect. Reviewed desktop Settings, 390px setup and 320px saved-account screenshots; keyboard sign-in and saved-account resume were exercised. Reproduce with `dotnet run --project tests/AIFront.ChatGpt.Tests` and the three account tests in [the browser harness](../../tests/AIFront.App.Tests/run.py), using its isolated settings and existing QA environment.

These browser journeys used simulated accounts, while protocol tests exercised the real adapter with synthetic HTTP responses and loopback callbacks. They preceded the native implementation and refresh regressions above. Zero live provider requests or real credential reads occurred. They do not qualify DevKit execution, live inference or distribution. [Run the existing sample](../../apps/AIFront.TestApp/README.md) for the equivalent reference-app route.

## Retained route details and evidence

Reviewed 2026-11-09 against OpenAI's documentation. The [direct adapter](../../src/AIFront.Providers.ChatGpt/) is implemented for local evaluation. It uses browser authorization and the user's ChatGPT entitlement without installing Codex, entering an API key or operating an inference relay.

A personal project running locally need not be open source: OpenAI lists local personal projects, open-source projects and selected private apps for ChatGPT plan usage. Paid or remotely hosted apps must request access before offering it to users. Identity-only sign-in has a separate, limited commercial-partner trial. Eligible Plus or Pro users must separately consent to plan usage. See the [cookbook](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt) and [quickstart](https://developers.openai.com/siwc/quickstart).

This repository's local proof of concept and each future embedding application must be assessed in their own distribution and hosting context. An open-source reusable component does not by itself establish that a private or paid host qualifies. This is an inference from OpenAI's app-specific eligibility language, not an approval determination. No license choice, publication, access request or distribution authorization is implied.

## Try the reference app

1. Run the [test app](../../apps/AIFront.TestApp/README.md), open Developer tools and choose **Your accounts**. Close Developer tools to use the product pane.
2. Open AI-front, choose **ChatGPT**, then **Continue with ChatGPT**. If another provider is already connected, use Settings → Choose provider.
3. In the system browser, sign in, review the **AI-front** registration and grant ChatGPT plan usage. Return to the app; successful authorization opens chat automatically. No inference occurs during sign-in.
4. Send a question. The host's bounded context is included automatically. Selecting the current provider resumes chat. **Settings → Change account** shows saved connections: **Open chat** reuses one, **Reconnect** starts sign-in again, and **Use another account** adds a connection. Disconnect clears local tokens; a warning explains if remote revocation could not be confirmed.

The account catalog supplies model names on each request. The initial adapter selects the first visible model in the server's order; this is an app selection policy, not a claim that the provider declares it the default. No model ID is bundled. Responses use the shared rich/plain normalization contract.

macOS uses Keychain. Windows uses current-user DPAPI with atomic encrypted-file replacement. The application's stable name also namespaces its local storage; unrelated embedding hosts must supply their own truthful app identity. Registration mappings and the installation's opaque host ID survive disconnect; tokens do not. Refreshes are serialized across instances/processes. Linux, mobile and browser-only credential/callback implementations remain unqualified.

## Qualification

- macOS: 24 offline protocol/lifecycle scenarios and all 14 browser journeys passed. Synthetic native storage testing covered 16 KiB round-trip, replacement and deletion in an isolated namespace. Desktop and narrow account screens were reviewed.
- The dependency audit, including transitive packages, reported no known vulnerabilities for the pinned identity-validation dependency.
- A real Firefox handoff reached OpenAI's **Connect AI-front to ChatGPT** plan-permission screen. Current-account selection and Open chat were exercised with a saved connection without repeating OAuth or sending a new prompt; no live inference was performed during the reuse fix.
- The reuse/navigation follow-up passes 15 Mac browser journeys and three focused Windows journeys, plus core checks and reviewed 1280/390/320px account layouts. [Progress](../PROGRESS.md) distinguishes this from the earlier full Windows run.
- Windows ARM64: 24 provider cases and isolated DPAPI storage passed on `989ecd3`; core/account lifecycle and all 14 browser journeys passed on `cba877a`. Chromium runs under x64 emulation; the storage/runtime checks are native ARM64. Earlier Codex CLI successes do not qualify this separate direct route's live inference.

## Integration acceptance

- Follow the documented [registration and sign-in flow](https://developers.openai.com/siwc/token-sharing-open-source/sign-in): stable per-installation host ID, browser authorization with PKCE, state and nonce, loopback `127.0.0.1` callback, issued client ID, verified ID token and granted plan-use scope. Identity alone does not enable inference. Preserve each account/workspace registration separately.
- Keep credentials in protected local runtime storage, never browser storage, frontend settings or logs. Access/refresh tokens never enter URLs; a retained ID-token hint goes only to the approved authorization endpoint, behind an opaque local launch action. Atomically replace rotating tokens and serialize refreshes. Support sign-out and report unconfirmed remote revocation. See [accounts and sessions](https://developers.openai.com/siwc/token-sharing-open-source/profiles-and-sessions).
- Retrieve account-specific models and use the public Responses endpoint with `store: false` and `stream: true`; require `response.completed` and handle failed, incomplete and interrupted streams. Feed completed content through the shared normalization and plain-fallback contract. See [models and inference](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference).
- Use the approved **Continue with ChatGPT** sign-in presentation, identify plan usage, and offer **Manage usage** including on usage-limit errors. Usage can consume the user's plan allowance or available credits; do not claim unlimited or cost-free usage. OpenAI documents shared Plus usage limits and user-managed limits in [accounts and sessions](https://developers.openai.com/siwc/token-sharing-open-source/profiles-and-sessions).
- Verify consent denial, missing entitlement, expired/revoked credentials, limit errors, cancellation, retry, account switching and credential isolation using offline fixtures before any owner-authorized live test. Preserve drafts and existing provider selection until the new setup is confirmed. A successful fixture or sign-in is not proof of live inference, host eligibility or distribution rights.
