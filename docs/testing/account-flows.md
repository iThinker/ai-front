# Manual account and provider qualification

Owner action is required before live sign-in, inference, paid use, or distribution. Do not record tokens, prompts containing personal data, or account identifiers in evidence. Record date, source revision, signed artifact hash, OS, Unity version, provider, adapter, account eligibility, and pass/fail with sanitized evidence. Each scenario is pending until performed; offline fixture results do not establish live-provider behavior.

For each implemented provider adapter and documented provider flow, including opt-in ChatGPT, the optional Claude Desktop context connector and provider-website fallbacks, review the relevant [provider documentation](../providers/README.md). Mark a scenario not applicable only with the reason and actual alternative behavior. Website fallback is not integrated inference. Confirm eligibility and distribution rights separately.

| Scenario | Expected evidence |
| --- | --- |
| Launch and sign in | Correct provider, explicit opt-in, expected browser and return; denied/cancelled and invalid callback handled safely |
| Session and model discovery | Eligible account, available models, no unsupported model claim; empty/error responses handled |
| Consent and context | Preview exactly what will be sent; deny, edit or change context invalidates prior consent; no game context sent without current consent |
| Claude Desktop context | Follow the provider guide; verify matching code, exact preview, expiry, read-only tool and revocation; no Claude credentials enter the plugin |
| Generation and interruption | Send and receive; stop/cancel, close, provider switch and logout during request; no late response reappears after revocation |
| Offline and recovery | Disconnect before and during sign-in/discovery/generation, restore connectivity, retry without leaking or duplicating a request |
| Revocation and expiry | Logout/revoke/expire while idle and in flight; fresh authorization required when appropriate; restart behavior matches documented persistence |
| Privacy | Credentials and history follow documented memory/persistence behavior; clear removes session content; inspect sanitized logs and browser state |
| Input and accessibility | Keyboard/focus, controller where supported, screen reader, IME composition, Unicode and long text on each qualified platform |
| Fallback | Official provider site opens intentionally; explain that external site has separate session and privacy behavior |

Run destructive account revocation only on a test account with owner approval. Verify any provider-specific edge cases and terms in the provider's own documentation before release.
