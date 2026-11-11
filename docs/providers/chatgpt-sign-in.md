# Sign in with ChatGPT

Reviewed: 2026-11-10. **Verdict: Conditional for the local reference app; distribution remains scoped.** Technical evidence: **offline/native tested; saved account observed**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | App-specific plan-use consent authorizes the user’s ChatGPT allowance; optional credits remain user-managed. Identity-only OAuth does not authorize inference. |
| Deployment/workload | Local personal projects and OSS eligible; selected private apps conditional. Private/free is not a blanket category. Paid/remote hosts request access, and SDK eligibility does not transfer to downstream hosts. |
| Primary permission source | [Cookbook](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt); reviewed today, not a legal approval. |

## Integration and constraints

Implemented macOS/Windows protected OAuth runtime, account-bound model discovery and Responses streaming; exact fixtures/native/account evidence below. Linux/browser/mobile unqualified. No tools requested; retention/training and user credits follow applicable account policy, not a promise derived from store:false. For any new adapter use the [onboarding gate](../spec/provider-onboarding.md) and [shared normalization/plain fallback](../spec/content.md); runtime availability does not establish permission.

## Evidence and next check

- **Next check:** Exercise direct-route terminal success and a usage-limit response with the existing saved connection; retain offline denial/revocation coverage.
- **Reopen trigger:** Changed plan consent/credits policy, new deployment or approved paid/hosted access.
- **Owner action:** Existing connected account; no installation or purchase. A successful response cannot approve distribution.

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
- A real Firefox handoff reached OpenAI's **Connect AI-front to ChatGPT** plan-permission screen. The owner subsequently connected their account. Current-account selection and Open chat were exercised with that saved connection without OAuth or a new prompt; no live inference was performed during the reuse fix.
- The reuse/navigation follow-up passes 15 Mac browser journeys and three focused Windows journeys, plus core checks and reviewed 1280/390/320px account layouts. [Progress](../PROGRESS.md) distinguishes this from the earlier full Windows run.
- Windows ARM64: 24 provider cases and isolated DPAPI storage passed on `989ecd3`; core/account lifecycle and all 14 browser journeys passed on `cba877a`. Chromium runs under x64 emulation; the storage/runtime checks are native ARM64. Earlier Codex CLI successes do not qualify this separate direct route's live inference.

## Integration acceptance

- Follow the documented [registration and sign-in flow](https://developers.openai.com/siwc/token-sharing-open-source/sign-in): stable per-installation host ID, browser authorization with PKCE, state and nonce, loopback `127.0.0.1` callback, issued client ID, verified ID token and granted plan-use scope. Identity alone does not enable inference. Preserve each account/workspace registration separately.
- Keep credentials in protected local runtime storage, never browser storage, frontend settings or logs. Access/refresh tokens never enter URLs; a retained ID-token hint goes only to the approved authorization endpoint, behind an opaque local launch action. Atomically replace rotating tokens and serialize refreshes. Support sign-out and report unconfirmed remote revocation. See [accounts and sessions](https://developers.openai.com/siwc/token-sharing-open-source/profiles-and-sessions).
- Retrieve account-specific models and use the public Responses endpoint with `store: false` and `stream: true`; require `response.completed` and handle failed, incomplete and interrupted streams. Feed completed content through the shared normalization and plain-fallback contract. See [models and inference](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference).
- Use the approved **Continue with ChatGPT** sign-in presentation, identify plan usage, and offer **Manage usage** including on usage-limit errors. Usage can consume the user's plan allowance or available credits; do not claim unlimited or cost-free usage. OpenAI documents shared Plus usage limits and user-managed limits in [accounts and sessions](https://developers.openai.com/siwc/token-sharing-open-source/profiles-and-sessions).
- Verify consent denial, missing entitlement, expired/revoked credentials, limit errors, cancellation, retry, account switching and credential isolation using offline fixtures before any owner-authorized live test. Preserve drafts and existing provider selection until the new setup is confirmed. A successful fixture or sign-in is not proof of live inference, host eligibility or distribution rights.
