# Windows local AI routes

Reviewed: 2026-11-10. **Verdict: conditional local-hardware alternatives, not personal subscription access. Evidence: docs only.** The [2026-11-08 platform report](../research/platform-assistants.md) records the earlier Windows investigation; no Windows model was installed or exercised. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Route | Entitlement and payer | Deployment permission and limits |
| --- | --- | --- |
| Windows AI language model (Phi Silica → Aion Instruct) | Eligible user's hardware/system model; not Microsoft Copilot subscription quota. User bears hardware, power and storage costs. | Conditional Windows app route. Phi Silica Limited Access Feature token required; announced Aion transition changes that gate. Personal-local/OSS/private-free/paid/downstream packaging still follows SDK/access terms; remote multi-user access is not established. |
| Foundry Local SDK | Local hardware, no Azure subscription or per-token bill; downloads/components still consume resources. | Candidate local application runtime. Runtime and individual model licenses must be checked separately for personal-local/OSS/private-free/paid/downstream redistribution. Remote hosting is a different deployment; not an automatic cloud-free subscription bridge. |

## Integration and constraints

**Windows built-in model.** [Microsoft's current API guide](https://learn.microsoft.com/en-us/windows/ai/apis/phi-silica) retains the Phi Silica access-token gate and documents Aion Insider rollout in November 2026, retail replacement planned January 2027. Eligible Copilot+ NPU and experimental GPU configurations differ. Query readiness before generation; GPU model acquisition can require several GB and explicit download consent. SDK/WinRT packaging, bounded history, streamed-terminal handling, cancellation and actual device privacy behavior remain untested here. No account OAuth or automatic cloud fallback is established by this route. Do not change Insider enrollment, registry settings or drivers merely to investigate access.

**Foundry Local.** [Microsoft's overview](https://learn.microsoft.com/en-us/azure/foundry-local/what-is-foundry-local) (updated October 22, 2026) describes an embedded SDK, model catalog and optional local server; Windows, Apple-silicon macOS and Linux are documented. Inference stays local; component/model downloads and optional diagnostic sharing remain distinct. Discover compatible catalog variants rather than bundle a model name. Exact model license, output/context limits, streaming completion, cancellation, local endpoint exposure, persistence and tool execution are unqualified. SDK compatibility with this repository's targets is unknown. A local runtime does not make host-file or tool access safe automatically.

Neither route needs a consumer account refresh/revocation mechanism; model installation/removal and runtime lifecycle replace that onboarding concern. Preserve drafts on unsupported/not-ready/busy failures, and do not initiate a download or generation simply by opening the frontend. Both require the shared [response normalization/plain fallback](../spec/content.md).

## Evidence and next check

- **Next check:** Choose a target Windows device and runtime, inspect license/access eligibility and query model readiness without downloading or generating. For Foundry, inspect a pinned runtime/model package manifest before recommending installation.
- **Reopen trigger:** Qualified target hardware, approved Windows access or completed Aion transition, and redistribution-compatible SDK/model terms.
- **Owner action:** None now. Existing Windows ARM64 VM provider tests do not qualify NPU/GPU models. No mandatory install, account purchase, model download or Insider change recommended; those actions cannot resolve license scope alone.
