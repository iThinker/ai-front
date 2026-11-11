# Replit AI Integrations and account plans

Reviewed: 2026-11-10. Verdict: **mismatch** for downstream user-owned inference funding; **unverified** delegated consumer-plan route. Evidence: **docs only**. Apply the [framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement / payer | Verdict |
| --- | --- | --- |
| Replit AI Integrations | App owner's Replit credits or organization | Mismatch for end users bringing their own entitlement |
| BYOK in a Replit app | Key owner pays external provider | Manual-key fallback mismatches onboarding |
| Replit account/Agent UI | Account plan | Own-product access; no independent consumer inference route established |

[AI Integrations](https://docs.replit.com/features/integrations/replit-ai-integrations) supplies managed model credentials and charges public API prices to the Replit app account; organizations pay for enabled organization apps. It currently requires a paid plan; Starter supports own keys instead. **Inference:** removing key entry does not remove host-developer inference liability when downstream users use that developer's app. A personal Replit app can spend its owner's credits, but that does not provide a reusable user-entitlement deployment.

## Integration and constraints

The same documentation supports general chat/content/analysis and multiple model protocols, but does not establish an app-specific authorization that charges every visitor's personal plan. Replit identity login alone is not inference consent. Source/model APIs and Replit account access must be kept separate. Account scopes, revocation/refresh, workspace selection and credential custody for an independent consumer route remain unknown.

[Terms](https://replit.com/terms-of-service) were updated 2026-08-03; Pro/Enterprise use a separate commercial agreement. Replit permits building apps within its platform, but portability, credential distribution, private/free or OSS delivery, paid hosting and unrelated SDK publishers need selected-route terms review. No locally installed transport/native architecture has been verified.

Do not silently select managed integrations: new app AI setup can enable that billed route automatically. Credit limits, additional spend and app/organization separation require enforcement. Selected models also change privacy: the integration documentation warns that free OpenRouter endpoints may train on and publish prompts/completions, unlike enterprise ZDR routing. Tool execution belongs to Agent/app configuration; it is not isolated by identity consent. Bounded history/context, assistant-only streaming, terminal errors, cancel and common rich/plain response handling remain untested.

- **Next check:** look for an approved visitor-owned inference authorization rather than app-owner credits; no installation needed.
- **Reopen trigger:** user-billed delegated route portable to independent hosts with enforceable no-developer liability.
- **Owner action:** none. No paid Replit upgrade, app creation or inference is justified to answer the present funding mismatch.
