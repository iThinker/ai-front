# Provider adapters

Each adapter exposes a descriptor and the same status, sign-in, sign-out, model discovery and send operations through `ProviderManager.get_adapter(provider_id)`. Unavailable operations raise `ProviderError`. The manager defaults to ChatGPT for compatibility.

Capabilities describe implemented adapter operations; account eligibility and explicit enablement still control availability. Streaming adapters yield `delta` events with `text` and a final `completed` event only after success. A `CancellationToken` can stop a response; cancellation raises `ProviderError` with code `response_cancelled`. ChatGPT supports streaming and best-effort cancellation. API key authentication is unavailable. Muse remains unconfigured until its provider is identified.
