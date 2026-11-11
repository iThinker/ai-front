# Poe authorization probe

Prepared 2026-11-10. The [standalone probe](../../apps/AIFront.PoeAuthProbe/README.md) tests official browser authorization and protected local storage. It has **no inference or model-catalog endpoint** and is not a Poe chat adapter.

## Owner flow

1. Open <http://localhost:5191/> while the probe is running and click **Connect with Poe**.
2. Sign in on Poe's official page if needed. Review the app and grant before approving; the issued credential can authorize use of the account's Poe points.
3. Return to the local page. Success means the OAuth credential was received and saved in protected storage. The page never displays the credential. Cancel or a failed attempt leaves an existing saved credential intact.
4. **Forget local credential** deletes only this probe's copy. To revoke provider access, use [Poe's key-management page](https://poe.com/api/keys). A stored credential is not continuous verification that it remains accepted remotely.

The callback is `http://localhost:5191/callback`. The [official OAuth guide](https://creator.poe.com/docs/external-applications/sign-in-with-poe) documents localhost callback allowance, PKCE, echoed state and an issued API key with nullable expiry. No client secret or manually copied user API key is needed. The owner-supplied public client ID is local configuration, not a credential or a billing key.

For a fresh checkout, set `AIFRONT_POE_CLIENT_ID` to your own public registration and run `dotnet run --project apps/AIFront.PoeAuthProbe` using .NET 8. The process binds IPv4 loopback only. Existing chat previews use other ports and are unaffected. The current owner's public ID is stored in ignored `.local/poe-auth/client-id.txt`; no owner configuration belongs in committed examples.

## What was verified

- Offline protocol cases: correct PKCE/scope, one-use and foreign/duplicate state, denied/expired/incomplete callbacks, cancellation before/during exchange, preserved credentials after failure, finite/null/invalid expiry, bounded token responses and sanitized errors.
- Actual local HTTP guards: foreign Host/Origin and missing/wrong browser token rejected; valid local start returns the fixed official authorization URL; forged/cancelled callbacks cannot persist a credential. No provider page was visited during these checks.
- Offline browser flow: keyboard connect, waiting/cancel, saved reconnect/forget, missing configuration/storage failures, desktop and 320px layout with reachable controls. The browser test intercepted APIs; the middleware checks above exercised the real server separately.
- Shared protected storage: existing ChatGPT storage names/public API retained, 24 ChatGPT offline scenarios passed, and isolated native synthetic tests covered large records, namespace separation, cross-process lease cancellation/release and deletion. No existing credentials were inspected or changed. Windows native execution was not repeated for this extraction.

Evidence is under ignored `.local/test-results/poe-probe-ui/`. Run the committed protocol suite with `dotnet run --project tests/AIFront.PoeAuthProbe.Tests`. Live consent, exchange and persistence remain owner checks until completed; no Poe inference ran.

## Limits and reusable findings

The [model-list documentation](https://creator.poe.com/api-reference/listModels) explicitly describes a public catalog. A successful catalog fetch cannot prove that a credential is valid, that a particular user may invoke a model, or that the user has points. It also says null pricing can mean free **or** request-based pricing; do not interpret missing pricing as zero cost.

Credential records are isolated by provider and exact public client registration, held in Keychain on macOS or current-user DPAPI on Windows. They never enter browser state or logs. Expiry/revocation and eligibility for actual requests need further scoped evidence. The [provider dossier](../providers/poe.md) retains its commercial/downstream terms questions; an OAuth success would not resolve them.
