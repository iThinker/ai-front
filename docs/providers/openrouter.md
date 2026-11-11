# OpenRouter

Reviewed: 2026-11-10. Scope: user-authorized OpenRouter account and routed inference. **Verdict: conditional. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

[OAuth PKCE](https://openrouter.ai/docs/guides/overview/auth/oauth) enables an application to obtain a user-controlled API key without asking the user to paste one. It spends the user's OpenRouter credits, not a subscription to the underlying model provider. The [terms](https://openrouter.ai/terms/) describe purchased credits; [support](https://openrouter.ai/support) also describes a small free allowance, so verify present eligibility rather than assuming either is permanent. Determine top-ups, key limits, fallback routing and account payer before offering this route; no developer billing fallback.

The model catalog and chat API can support an application-owned chat; discover permitted text models and send bounded history. Streaming terminal errors, cancellation and model fallback require qualification. The key needs protected storage, revocation and account isolation; callback schemes and registration requirements depend on platform. Provider selection and [privacy/logging controls](https://openrouter.ai/docs/features/privacy-and-logging) matter because routed requests reach upstream services. Disable tools unless explicitly implemented; evaluate model-specific tool behavior and data handling.

Personal local, open-source, private/free, paid, remotely hosted and SDK distribution across independent publishers each need terms and platform review; the existence of OAuth is not blanket approval. No registration, login, request or purchase was made.

- **Next check:** Verify OAuth callback and limit enforcement, payer, upstream routing, and commercial/downstream SDK terms with official documentation or provider clarification; apply the [onboarding gate](../spec/provider-onboarding.md).
- **Reopen trigger:** Confirmation of these conditions or changed terms and billing.
- **Owner action:** None now. A free account may eventually test authentication, but cannot prove distribution permission; do not purchase credits.
