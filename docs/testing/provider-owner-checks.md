# Owner installation and account shortlist

Reviewed 2026-11-10. This list prioritizes the next useful evidence, not all researched services. [Provider dossiers](../providers/README.md) retain restrictions and alternatives. No purchase, inference request or commercial approval follows from installing or signing in.

## Worth doing now

| Priority | Install / account | What the next check establishes | Limit |
| --- | --- | --- | --- |
| 1. Junie Lite | **Already installed**: official Junie 26.11.1 (4020.7), macOS ARM64. Use an existing JetBrains account or register a free one; no card required | Whether ordinary browser login supplies the documented free tier and can later authenticate a scoped ACP/editor session without pasted tokens | General-host permissions remain unresolved. Observed help says terminal tools remain in noninteractive mode; login does not make it safe to embed in arbitrary apps |
| 2. Poe | **No desktop app needed.** Create/use a free Poe account in the browser and check whether the public client-registration page is available | Personal OAuth client registration, local callback, scope and model-catalog availability through the documented external-client route | No paid-model test on a free account. Paid models require the user's subscription/add-on points; commercial/downstream API-terms scope still needs reconciliation |
| 3. Cursor | Create/use a free account at [Cursor](https://cursor.com/). A desktop install is not needed for the planned SDK authentication/catalog investigation | Official SDK browser login, selected user/workspace, account model catalog and available plan/credit controls | SDK user keys are documented to use the user's plan/pools. Free-account capability and included-only enforcement still need an actual check; no upgrade, prepaid purchase or account merger |

### Junie: owner steps

1. Open [JetBrains Account](https://account.jetbrains.com/) and create a free account if needed. The provider documents [Junie Lite](https://junie.jetbrains.com/docs/junie-lite.html) as a standing no-card tier, not a trial.
2. In Terminal, from this repository's root, start the installed official client in a fresh empty directory:

   ```sh
   junie_binary="$PWD/.local/tools/junie/4020.7/Applications/junie.app/Contents/MacOS/junie"
   cd "$(mktemp -d)"
   "$junie_binary" --skip-update-check
   ```

3. Choose **Continue with JetBrains account**, complete browser sign-in and personally review any agreement. Do not add API keys or buy a plan. Confirm Lite is available in the model selector; do not submit a prompt for this authentication check.
4. Report whether sign-in completed and Lite appears. The next scoped investigation is cached-login ACP behavior and effective configuration/tool isolation, not unrestricted general chat.

The [installation record](junie-installation.md) includes the vendor hash, JetBrains signature/notarization and successful network-denied help checks. Only version/help was run by the agent; no login, agreement acceptance or inference occurred. No global CLI shim or shell-profile edit was installed. These owner steps are ordinary personal official-client evaluation, not a declaration that third-party/general-host use is allowed.

### Poe: owner steps

1. Sign up or sign in at [Poe](https://poe.com/) without purchasing a subscription or points.
2. Open [Poe's client page](https://poe.com/api/clients) and check whether **Create client** is available. A later local test will use an app-specific public client ID and PKCE; do not create, copy or send a personal API key.
3. Report whether the page is available and whether you already have a subscription. Free-account authentication/catalog checks are distinct from model invocation; no paid inference is needed to test registration.

The owner has now supplied a public client ID, and [the local authorization probe](poe-authentication.md) is ready at <http://localhost:5191/>. Use **Connect with Poe**, complete the provider consent and return to the status page. This probe does not send model requests. Its public catalog is not an authentication or entitlement check.

The [official external-client guide](https://creator.poe.com/docs/external-applications/external-application-guide) describes alternative chat UIs funded by user points; [OAuth guidance](https://creator.poe.com/docs/external-applications/sign-in-with-poe) documents client registration. [The dossier](../providers/poe.md) retains the API-terms conflict and release gates. This is an auth-only local investigation, not commercial-release clearance or an assurance that every free account has model access.

### Cursor: owner steps

1. Create or reuse a personal [Cursor account](https://cursor.com/) without upgrading, adding prepaid credit or enabling auto top-up. Do not merge existing X/Grok accounts for this investigation.
2. Check the account's plan and billing workspace. Report whether it is Free or an existing paid plan; do not copy API keys or credentials.
3. A later small SDK test can invoke its documented browser login and list account-specific models without inference. [The SDK's Usage and billing section](https://prod.cursor.com/docs/sdk/typescript) explicitly shares plan/pool behavior with other Cursor surfaces; [the dossier](../providers/cursor.md) records prepaid/overage/subagent and deployment limits. This is now an authentication/runtime candidate, not an unresolved assumption that all SDK usage needs separate API billing.

The official CLI is now installed for a separate client investigation. From the repository root:

```sh
cd .local/tools/cursor/empty
../2026.11.10-731fb78/cursor-agent login
../2026.11.10-731fb78/cursor-agent status
```

Finish the browser login before running status. The CLI and SDK keep separate authentication; this does not authenticate the future SDK probe or add a Cursor button to AI-front. [Installation details](cursor-installation.md) record the exact offline verification. No API key needs to be copied and no inference is needed for this check.

## Existing setups and later options

- **ChatGPT/Codex and GitHub Copilot:** already installed/connected in the recorded environments. No reinstall needed. Existing evidence and scoped live permissions remain in [progress](../PROGRESS.md); direct ChatGPT, Codex CLI, and Copilot SDK are different routes.
- **Meta Muse Code and Mistral Vibe Code:** tell us if you already have an eligible account. Official programmable client routes are worth further inspection; environment-key precedence, privacy/tools, free-mode/overage and deployment scope need answers before new subscriptions are justified.
- **Qwen Code:** current browser subscription route requires Plus/Pro; do not buy it to answer policy questions or expect the discontinued free OAuth quota.
- **Hugging Face / OpenRouter / Puter:** optional later user-credit alternatives, not access to another provider's subscription. Their account/limit/router questions can be researched before adding more accounts.
- **Ollama / LM Studio / Apple / Windows local models:** no paid AI plan is intrinsically needed for local computation, but this is a separate hardware-funded path. No model/runtime downloads were made for this task; add them only for a deliberate local-model investigation.
- **Antigravity, Gemini individual CLI, unapproved coding-plan SDKs, Claude without an eligible plan, and consumer-chat products without an established delegated route:** keep their dossiers; another installation or purchase will not resolve the stated blocker.

## Capture evidence without secrets

Record app/version, OS/architecture, chosen account type/tier, safe success/error text, quota/fallback controls and whether any request was actually sent. Never paste credentials, cookies, auth files or full authorization URLs. Authentication success, technical inference success and deployment permission are different results. A discovered limitation updates the dossier and next decision instead of being hidden by an API-key fallback.
