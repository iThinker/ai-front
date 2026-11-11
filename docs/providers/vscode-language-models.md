# VS Code Language Model host API

Reviewed: 2026-11-10. **Verdict: conditional for a VS Code extension; unverified for an external application's inference bridge. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement/payer | Deployment/workload |
| --- | --- | --- |
| VS Code `vscode.lm` | Host-selected model provider; Copilot consent and quota required. Exact Free/paid allowance and overage depend on account/provider; no developer-funded fallback. | Candidate inside VS Code. Personal local/OSS/private-free/paid publication all require applicable host/provider terms. Remote extension hosts and downstream external applications need separate qualification. This is not consumer Microsoft Copilot OAuth. |

## Integration and constraints

The [official API guide](https://code.visualstudio.com/api/extension-guides/ai/language-model) documents user-initiated model selection/consent, user and assistant history, bounded model inputs, streamed responses, cancellation tokens and permission/quota errors. Discover models rather than copy the guide's illustrative model names. Handle errors during stream consumption. No runtime test or adapter exists here.

VS Code owns authentication; no token extraction is needed. Native, remote and browser extension hosts have different capabilities; a desktop extension result would not qualify mobile, console or a standalone library. Credential refresh, multiple-account selection, effective tool isolation and provider retention/training remain unverified. Model access does not itself authorize external relaying or unrestricted noncoding workloads.

Marketplace guidance links the [Copilot extensibility policy](https://docs.github.com/en/early-access/copilot/github-copilot-extensibility-platform-partnership-plugin-acceptable-development-and-use-policy). It requires applicable terms, privacy/transparency and authorized data use; its partnership wording warrants clarification before assuming universal external-host rights. Source license, extension publication and service entitlement are separate.

## Evidence and next check

- **Next check:** Build an offline mock host adapter testing absent models, denied consent, mid-stream failure, cancellation and normalized/plain replies. Review intended workload and deployment terms before a live test.
- **Reopen trigger:** Host/provider guidance establishing external application bridging, or verified in-editor runtime/account behavior for a narrower implementation.
- **Owner action:** None for offline work. Existing VS Code/Copilot setup may later suffice for a user-initiated account test; no purchase recommended. Testing cannot establish external-host permission.

Apply the [onboarding gate](../spec/provider-onboarding.md) and [response contract](../spec/content.md) if this becomes an implementation candidate.
