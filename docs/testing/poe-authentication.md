# Poe authorization probe

Updated 2026-11-10. Owner authorization completed; safe status reports a saved credential with no expiry. The [standalone probe](../../apps/AIFront.PoeAuthProbe/README.md) tests official browser authorization and protected local storage. It has **no inference or model-catalog endpoint** and is not a Poe chat adapter.

## Owner flow

1. Run the VS Code task **AI-front: Poe sign-in probe** and keep it running. Open <http://localhost:5191/> and click **Connect with Poe** if no credential is saved. The native host opens the OS default browser even when the local page is embedded in VS Code. Its existing Poe session may avoid another login. With a saved credential, use **Open chat** directly and follow the chat-preview steps below.
2. Sign in on Poe's official page if needed. Review the app and grant before approving; the issued credential can authorize use of the account's Poe points.
3. Return to the local page. Success means the OAuth credential was received and saved in protected storage. The page never displays the credential. Cancel or a failed attempt leaves an existing saved credential intact.
4. **Forget local credential** deletes the saved credential shared with the chat preview for this public client. To revoke provider access, use [Poe's key-management page](https://poe.com/api/keys). A stored credential is not continuous verification that it remains accepted remotely.

Cancel invalidates the current callback; it cannot reliably close an operating-system browser tab. Close any leftover provider tab manually. If the server stops, the UI reports disconnection and disables stale actions; it does not claim that an unreachable server processed cancellation. Restart the task to recover. Refresh an already-open page after updating its JavaScript.

The callback is `http://localhost:5191/callback`. The [official OAuth guide](https://creator.poe.com/docs/external-applications/sign-in-with-poe) documents localhost callback allowance, PKCE, echoed state and an issued API key with nullable expiry. No client secret or manually copied user API key is needed. The owner-supplied public client ID is local configuration, not a credential or a billing key.

For a fresh checkout, set `AIFRONT_POE_CLIENT_ID` to your own public registration and run `dotnet run --project apps/AIFront.PoeAuthProbe` using .NET 8. The process binds IPv4 loopback only. Existing chat previews use other ports and are unaffected. The current owner's public ID is stored in ignored `.local/poe-auth/client-id.txt`; no owner configuration belongs in committed examples.

## What was verified

- Offline protocol cases: correct PKCE/scope, one-use and foreign/duplicate state, denied/expired/incomplete callbacks, cancellation before/during exchange, preserved credentials after failure, finite/null/invalid expiry, bounded token responses and sanitized errors.
- Actual local HTTP guards: foreign Host/Origin and missing/wrong browser token rejected; forged/cancelled callbacks cannot persist a credential. The original probe returned the official authorization URL; the current flow delegates its launch to the native host without returning it to browser JavaScript. No provider page was visited during those guard checks.
- Offline browser flow: keyboard connect, waiting/cancel, saved reconnect/forget, missing configuration/storage failures, desktop and 320px layout with reachable controls. The browser test intercepted APIs; the middleware checks above exercised the real server separately.
- Shared protected storage: existing ChatGPT storage names/public API retained, 24 ChatGPT offline scenarios passed, and isolated native synthetic tests covered large records, namespace separation, cross-process lease cancellation/release and deletion. No existing credentials were inspected or changed. Windows native execution was not repeated for this extraction.

Evidence is under ignored `.local/test-results/poe-probe-ui/`. Run the committed protocol suite with `dotnet run --project tests/AIFront.PoeAuthProbe.Tests`. The owner subsequently completed consent and safe status reports a saved credential with no expiry. No agent-initiated Poe inference ran and no successful live reply was verified.

A follow-up reproduced a stopped local server behind a stale Cancel button. The persistent VS Code task and launcher replace the transient launch. Offline UI recovery checks cover failed cancellation, bounded requests, reconnect and delayed stale status replies; a local online Begin → Cancel → rejected late callback also passed without following the Poe URL or exchanging a key. The page was visibly opened in external Firefox with the owner's existing Poe session available.

## Limits and reusable findings

The [model-list documentation](https://creator.poe.com/api-reference/listModels) explicitly describes a public catalog. A successful catalog fetch cannot prove that a credential is valid, that a particular user may invoke a model, or that the user has points. It also says null pricing can mean free **or** request-based pricing; do not interpret missing pricing as zero cost.

Credential records are isolated by provider and exact public client registration, held in Keychain on macOS or current-user DPAPI on Windows. They never enter browser state or logs. Expiry/revocation and eligibility for actual requests need further scoped evidence. The [provider dossier](../providers/poe.md) retains its commercial/downstream terms questions; OAuth success does not resolve them.

## Chat preview

Run both persistent VS Code tasks **AI-front: Poe sign-in probe** and **AI-front: Poe chat preview**. The probe's **Open chat** link opens <http://127.0.0.1:5192/?provider=poe>; the preview can also be launched with `scripts/run-poe-chat.sh` or `scripts/run-poe-chat.ps1`. The shared app reuses the saved credential and requires an explicit selection from the public text-model catalog. A catalog listing does not establish account entitlement or pricing.

The shared chat supports normalized streaming, bounded context and history, failure recovery, Retry and Stop. A 401 prompts reconnection; 403 indicates model or plan permission, 402 points, and 429 limits. There is no automatic retry, provider fallback or top-up. The native desktop host opens authorization in the operating system's default browser without `window.open`; remote or pure-web deployments need a user-device bridge. The probe callback is `http://localhost:5191/callback`; the reference app callback is `http://localhost:5192/account/poe/callback`.

Use **Change model** beside the current model in Chat or at the top of Settings. Back or choosing the same model keeps the conversation. Choosing a different model starts a new conversation and keeps an unsent question; send it explicitly. Usage/help/assistant links also use the external-browser host. The actual VS Code usage-link handoff was observed in Firefox, and six focused offline browser journeys cover recovery and link activation. The reported `assistant` failure still needs scoped live evidence; do not assume changing models resolves account access or point limits.

Poe protocol, core and desktop suites passed on macOS. Browser coverage comprised a 16/17 full run and four focused cases after correcting a stale Retry test; this is not a final full 17/17 run. On Windows at `5f3ae85`, Poe, core and desktop suites and three focused browser fixtures passed. The OS accepted the browser launch and the fixture URL was reached, but visibility was unconfirmed due to a Windows update. Later `61ac0fd` and `7f1037b` changes received focused macOS checks only. These checks do not establish live inference or production readiness.
