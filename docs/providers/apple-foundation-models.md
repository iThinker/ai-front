# Apple Foundation Models

Reviewed: 2026-11-10. Scope: Apple on-device Foundation Models framework. **Verdict: conditional local alternative; not a paid personal subscription. Evidence: docs only.** Follow the [research framework](../research/provider-framework.md).

Apple documents a native Swift [Foundation Models framework](https://developer.apple.com/foundation-models-framework/) with an on-device Apple Intelligence model for app features and offline operation. The user's supported device supplies compute; there is no model-provider subscription or developer inference account in this route. Apple also describes Private Cloud Compute and third-party server models through the framework: these are distinct routes with separate eligibility, funding and privacy, not automatic local fallbacks.

The [framework reference](https://developer.apple.com/documentation/foundationmodels) identifies device support, dialog, guided generation and tool calling. Check OS/version, hardware, region, language, model availability and a native bridge for each target; offer an unavailable state if the on-device model cannot run. No provider sign-in is established as necessary for this on-device route. Apple controls model availability rather than exposing an ordinary remote model catalog. Qualify bounded history, streaming, terminal errors, cancellation and response normalization. Do not register tools unless intended. Local processing is documented; retention, telemetry and host memory access still require platform-specific evaluation.

Apple presents the framework for app integration, but personal local, open-source, private/free, paid, hosted and reusable SDK distribution must each be assessed against the applicable developer agreement and platform rules. Hardware and operating-system availability limit portability. No native build, model use or account action was performed.

- **Next check:** Inspect the current OS availability, licensing and model session APIs; build offline fixtures before any device test under the [onboarding gate](../spec/provider-onboarding.md).
- **Reopen trigger:** Supported target, deployment rights and verified local behavior.
- **Owner action:** None now; an eligible device can later test availability without purchasing a plan.
