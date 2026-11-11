# Microsoft consumer Copilot

Reviewed: 2026-11-10. **Verdict: Unverified consumer Microsoft Copilot route.** Technical evidence: **docs only; see linked route evidence**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | Consumer Microsoft Copilot is distinct from GitHub Copilot and Microsoft 365 work licensing. Microsoft account identity does not authorize inference; no consumer delegated quota/payer contract found. |
| Deployment/workload | No public consumer embedding route established for personal-local, OSS, private-free, paid, remote or downstream SDK use. This is missing evidence, not a universal prohibition. Microsoft 365 APIs require separate work-oriented qualification. |
| Primary permission source | [Microsoft 365 Copilot APIs](https://learn.microsoft.com/en-us/microsoft-365/copilot/extensibility/copilot-apis-overview); reviewed today, not a legal approval. |

## Integration and constraints

Docs only. Consumer callback/credential ownership, model discovery, streaming, context, cancellation, tool isolation, retention and limits are unknown; therefore no adapter or runtime claims. See [GitHub SDK](copilot-cli.md) and [VS Code host API](vscode-language-models.md) for distinct candidates. For any new adapter use the [onboarding gate](../spec/provider-onboarding.md) and [shared normalization/plain fallback](../spec/content.md); runtime availability does not establish permission.

## Evidence and next check

- **Next check:** Find an official consumer inference delegation specification or obtain provider clarification before installation work.
- **Reopen trigger:** Published consumer app authorization, billing and deployment guidance.
- **Owner action:** None; consumer sign-in or opening the website would not resolve API access.

## Retained route details and evidence

Checked 2026-11-08. No public supported route was found for a third-party Unity game to invoke inference under a player's consumer Microsoft Copilot subscription or embed its chat with game context. Microsoft describes [consumer access](https://support.microsoft.com/en-gb/microsoft-365-copilot/what-s-the-difference-between-microsoft-copilot-free-and-copilot-in-microsoft-365) through Microsoft apps and the web. Microsoft account OAuth alone is not evidence of Copilot inference authorization.

The documented [Microsoft 365 Copilot APIs](https://learn.microsoft.com/en-us/microsoft-365/copilot/extensibility/copilot-apis-overview) have work-oriented licensing and app registration requirements; do not assume they accept consumer subscriptions or provide the requested consumer chat. Commercial Unity use, context input, and standalone client support remain unverified. No login or inference was performed. Ask [Microsoft support](https://support.microsoft.com/en-us/support/get-help/get-help-for-microsoft-personal-account-users) about delegated consumer inference and commercial embedding.
