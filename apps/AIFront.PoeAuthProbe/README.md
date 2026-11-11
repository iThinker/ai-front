# Poe sign-in research probe

Requires .NET 8 and protected macOS Keychain or Windows DPAPI storage. Set the nonsecret public `AIFRONT_POE_CLIENT_ID` environment variable, then run from the repository root:

```sh
dotnet run --project apps/AIFront.PoeAuthProbe
```

For the prepared Mac checkout, run the persistent VS Code task **AI-front: Poe sign-in probe**, or `./scripts/run-poe-auth.sh` in a terminal you keep open. The launcher reads the public ID from the environment or ignored `.local/poe-auth/client-id.txt` and resolves the installed SDK. A transient agent command is not a durable host for an interactive login.

Open http://localhost:5191. The probe binds only IPv4 loopback. Clicking **Connect with Poe** opens official consent in a new tab. Cancel invalidates the pending callback; failed reconnects preserve an existing credential. Callbacks expire after five minutes and require the original state. No inference or model-catalog endpoint is implemented.

Open the local page in your normal external browser to reuse its existing Poe login; an embedded browser has a separate session. Cancel tries to close only the tab this page opened; a remaining provider tab can be closed manually. If the local server disappears, the page disables stale actions and reports that cancellation cannot be confirmed. It reconnects when the server returns; old status responses cannot overwrite a later action.

The callback is exactly `http://localhost:5191/callback`. Poe's [official guide](https://creator.poe.com/docs/external-applications/sign-in-with-poe), reviewed 2026-11-10, permits localhost callbacks without registration. The guide documents mandatory PKCE, state echo and a user API key. Its response includes `api_key_expires_in`, either seconds or null for no expiry; a missing field fails closed. Connection proves receipt/storage of that key only; account identity, entitlement, quota, inference and deployment permissions remain unverified.

**Forget local credential** deletes this probe’s protected copy. Provider revocation is a separate owner action at https://poe.com/api/keys. Keys use a separate `Poe` storage scope bound to the exact public client ID and are never displayed. Changing the client ID does not reuse another registration’s key. No owner client ID or credential belongs in source control.

Run offline checks with `dotnet run --project tests/AIFront.PoeAuthProbe.Tests`.
