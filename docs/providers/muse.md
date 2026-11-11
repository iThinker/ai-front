# Meta Muse Code

Reviewed: 2026-11-10. Scope: Meta Muse Code subscription, installed CLI and preview SDK. **Verdict: conditional for the documented coding-agent SDK; unverified for AI-front general chat and distributed hosts. Evidence: docs only.** “Muse” was originally unidentified; this assessment is for Meta’s product and does not identify any other product that name might mean. Follow the [research framework](../research/provider-framework.md).

## Entitlement and deployment

[Subscriptions](https://dev.meta.ai/docs/muse-code/subscriptions) work only through Muse Code CLI signed in with a Meta Model API account, using its automatically connected credential. Extra API keys are billed pay-as-you-go, not to the plan. The [product page](https://dev.meta.ai/products/muse-code) advertises paid monthly tiers and Mac/Windows; the [SDK announcement](https://dev.meta.ai/resources/blog/muse-code-new-plans-and-features) also describes macOS/Linux installation. Version, architecture, Windows support details and any free entitlement need checking. Regional and age eligibility applies. Plan limits refresh; higher tiers are paid, and no automatic paid API fallback is established. A developer-funded or manually pasted key is a product mismatch.

Meta describes its [preview TypeScript SDK](https://dev.meta.ai/resources/blog/muse-code-new-plans-and-features) spawning a local `muse` host over standard I/O, streaming sessions and mediating tool permission requests. This establishes an intended programmable coding-agent route, but does not establish whether subscription-backed SDK hosting covers general chat, unrelated embedding hosts, or personal local, OSS, private/free, paid and remote distribution. [Model API terms](https://dev.meta.ai/legal/terms-of-service) distinguish integrated products from restricted standalone or gateway access, limit key sharing and downloaded materials; applicable SDK and binary license and scope remain unresolved. A working protocol does not resolve those permissions.

## Authentication, behavior and privacy

[Authentication documentation](https://dev.meta.ai/docs/muse-code/auth) describes browser sign-in, stored credentials and logout. An environment API key takes precedence over the browser session, potentially changing the payer; isolate and verify effective authentication rather than importing credentials. Account switching, refresh and protected storage need review.

Session streaming is documented; model availability, bounded history, assistant-only extraction, terminal errors, cancellation and independent runtime versions remain untested. The agent can use tools, hooks and workspace configuration; denying a tool request alone does not establish startup isolation. The [changelog](https://dev.meta.ai/docs/muse-code/changelog) describes hooks and configurable permission profiles.

Subscriptions default to [Contributor mode](https://dev.meta.ai/help/subscriptions/muse-code-contributor-mode), allowing Meta to train on prompts, files, context and output; sensitive, confidential or personal information must not be submitted to discounted services. It can be disabled, with less usage. [Headless defaults vary with saved configuration](https://dev.meta.ai/docs/muse-code/subscriptions); a per-run override is documented, but SDK propagation and effective mode require proof. Standard and contributor privacy are distinct.

- **Next check:** Read the SDK and binary license and obtain clarification on subscription-backed general-chat and unrelated-host distribution; then inspect authentication precedence and effective tool/privacy isolation before considering an offline fixture.
- **Reopen trigger:** Meta expressly permits this general-chat workload and the target SDK/host deployments with the subscription, and documents enforceable credential and Contributor-mode behavior.
- **Owner action:** None; no install, login, inference or purchase. An existing subscription could later test runtime behavior but cannot establish distribution rights.
