# AI-front architecture

## Components

```mermaid
flowchart LR
    V[Frontend view] <-->|Commands / immutable view state| VM[AI-front ViewModel]
    VM --> P[Provider service and chat session]
    VM --> C[Host context source]
    VM --> S[Nonsecret setup store]
    P --> A[Approved provider client or SDK]
```

The **view** renders state and forwards user commands. Navigation, setup validation, turn ownership, retries, history and context rules belong to the **ViewModel**, which has no browser, engine, filesystem or UI dependency. This MVVM separation allows headless tests and alternate rendering implementations.

The **provider service** supplies setup readiness and creates sessions. Provider descriptors supply names, icons, instructions and links. Each adapter owns provider-specific protocol and error normalization. Reuse existing clients without letting transport details determine the screen flow.

The **host** supplies bounded read-only context and native presentation/lifecycle integration. It chooses which contextual facts are appropriate. AI-front prepares context on opening and captures a new immutable snapshot before each attempt. Provider calls receive that snapshot; changes to the host during a turn affect only later attempts.

The **setup store** saves only validated nonsecret configuration. Credentials remain in the provider's approved authentication mechanism. Saved configuration is rechecked on opening; an existing path or previous confirmation alone is not evidence that setup is still usable.

## State and concurrency

- View state is an immutable snapshot. Rendering must not mutate domain state.
- Every send/retry has a unique attempt identity. Late callbacks from cancelled or replaced attempts cannot alter current state or history.
- Closing cancels work and invalidates pending setup callbacks. Setup checks and context capture accept cancellation. Navigation must not permit a stale check to activate a provider.
- Only successful complete turns enter model conversation history. Failed/cancelled partial replies can remain visibly marked but must not become successful history.
- Transcript and draft persistence are memory-only in version 0.1. Provider clients may have their own retention, documented per adapter.
- Defaults: message 16 KiB; context plus guidance 16 KiB UTF-8, depth eight; reply 64 KiB; model history at most 20 completed turns and 64 KiB serialized; visible history 256 KiB; request deadline 120 seconds. Overflow must be bounded and visible, not cause an unbounded queue or hidden resend.
- Context must be valid JSON with unambiguous field names. Capture failure, malformed data or exceeded limits aborts that attempt; stale context is never substituted.

## Trust and funding

There is no required AI-front-operated inference relay. Requests use the selected user's provider entitlement; no developer-funded fallback or shared billable key is supplied. A public, non-billable authentication client identifier is permissible when the provider supports that flow.

Credentials, private authentication output and raw provider diagnostics must not enter view state, context, logs or setup files. The renderer necessarily receives chat text; this architecture does not protect against a malicious host reading its own process memory. Supported providers and platforms need separate qualification; the current CLI experiments are not proof of commercial distribution eligibility.

## Test app only

The reference test app is an ASP.NET Core loopback process serving a browser view. Its HTTP endpoints are a test harness around the ViewModel, not the production integration API. Native frontends can call equivalent commands directly. The sample host binds locally, rejects unrelated origins/hosts, bounds requests and supplies no remote relay.

Fixtures are the default and use synthetic data. The context editor and fault controls are separate from the AI-front UI. Installed-client mode is explicit; it must not automatically install clients, log in, send prompts or fall back to API billing. Development settings and real-client setup are isolated from simulated setup.
