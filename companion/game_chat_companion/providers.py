"""Provider registry and compatibility facade for the companion."""

from .adapters import ProviderError, create_adapters


class ProviderManager:
    """Dispatch provider operations; ChatGPT remains the default provider."""

    def __init__(self, callback_url="http://127.0.0.1:47653/auth/callback", enabled=False,
                 *, oauth=None, transport=None, client_factory=None):
        self._adapters = create_adapters(callback_url=callback_url, enabled=enabled, oauth=oauth,
                                         transport=transport, client_factory=client_factory)

    def get_adapter(self, provider_id="chatgpt"):
        """Return a registered adapter or a safe error for an unknown provider."""
        try:
            return self._adapters[provider_id]
        except (KeyError, TypeError):
            raise ProviderError("unknown_provider", "The selected provider is unavailable.", 400) from None

    def status(self):
        return {provider_id: adapter.status() for provider_id, adapter in self._adapters.items()}

    def begin_login(self, provider_id="chatgpt"):
        return self.get_adapter(provider_id).begin_login()

    def handle_callback(self, query, provider_id="chatgpt"):
        return self.get_adapter(provider_id).handle_callback(query)

    def logout(self, provider_id="chatgpt"):
        return self.get_adapter(provider_id).logout()

    def list_models(self, provider_id="chatgpt"):
        return self.get_adapter(provider_id).list_models()

    def send(self, messages, model_id, instructions="", provider_id="chatgpt"):
        return self.get_adapter(provider_id).send(messages, model_id, instructions)

    def set_remember_session(self, enabled, provider_id="chatgpt"):
        return self.get_adapter(provider_id).set_remember_session(enabled)

    def stream_reply(self, messages, model_id, instructions="", provider_id="chatgpt", cancellation=None):
        """Yield text deltas and a completion event, or raise a safe provider error."""
        return self.get_adapter(provider_id).stream_reply(messages, model_id, instructions, cancellation)
