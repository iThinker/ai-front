from copy import deepcopy
import logging
import threading
import time
from typing import Any, Dict, List, Mapping

from ..base import CancellationToken, collect_reply
from .oauth import HttpTransport, OAuthSession, ProviderError, RESOURCE, provider_error


def _sdk_client(access_token: str):
    from openai import DefaultHttpxClient, OpenAI

    for name in ("openai", "httpx", "httpcore"):
        logger = logging.getLogger(name)
        logger.handlers = [logging.NullHandler()]
        logger.propagate = False
    return OpenAI(api_key=access_token, base_url=RESOURCE, max_retries=0, timeout=60,
                  http_client=DefaultHttpxClient(follow_redirects=False, trust_env=False))


class ChatGPTAdapter:
    """ChatGPT account adapter; ``enabled`` opts into the experimental route.

    The host must serve ``callback_url`` before calling ``begin_login``.
    """

    descriptor = {"id": "chatgpt", "label": "ChatGPT", "site": "https://chatgpt.com",
                  "usageUrl": "https://chatgpt.com/settings/usage",
                  "authenticationModes": {"consumerAccount": "experimental", "apiKey": "unavailable"},
                  "capabilities": {"modelDiscovery": True, "inference": True, "streaming": True, "cancellation": True}}

    def __init__(self, callback_url: str = "http://127.0.0.1:47653/auth/callback",
                 enabled: bool = False, *, oauth=None, transport=None, client_factory=None):
        self.enabled = enabled
        self._transport = transport if transport is not None else HttpTransport()
        self._oauth = oauth if oauth is not None else OAuthSession(callback_url, transport=self._transport)
        self._client_factory = client_factory if client_factory is not None else _sdk_client
        self._lock = threading.RLock()
        self._models = []
        self._models_generation = None
        self._last_error = None

    def status(self) -> Dict[str, Any]:
        """Return provider capabilities for the trusted companion UI only."""
        auth = self._oauth.status()
        if not self.enabled:
            auth = {**auth, "authenticated": False, "planEnabled": False, "pending": False}
        with self._lock:
            models = [dict(model) for model in self._models] if auth["authenticated"] else []
            chatgpt = {"mode": "integrated" if self.enabled else "website",
                       "enabled": self.enabled, "models": models, **auth}
            if self._last_error:
                chatgpt["error"] = self._last_error
            return {**deepcopy(self.descriptor), **chatgpt}

    def begin_login(self) -> str:
        """Return the system-browser sign-in URL without credentials in its query."""
        self._require_enabled()
        return self._oauth.begin_login()

    def handle_callback(self, query: Mapping[str, str]) -> None:
        """Verify OAuth callback and discover models without failing a valid login."""
        self._require_enabled()
        self._oauth.handle_callback(query)
        with self._lock:
            self._models = []
            self._models_generation = None
            self._last_error = None
        if self._oauth.status()["planEnabled"]:
            try:
                self.list_models()
            except ProviderError as error:
                with self._lock:
                    self._last_error = error.message

    def logout(self) -> Dict[str, Any]:
        """Sign out and clear cached account-specific model choices."""
        result = self._oauth.logout()
        with self._lock:
            self._models = []
            self._models_generation = None
            self._last_error = None
        return result

    def set_remember_session(self, enabled: bool):
        """Set whether the account session is saved in the OS credential vault."""
        self._require_enabled()
        self._oauth.set_remember_session(enabled)
        return self.status()

    def list_models(self) -> List[Dict[str, str]]:
        """Discover visible models in provider order; never choose a default."""
        self._require_enabled()
        with self._lock:
            self._models = []
            self._models_generation = None
        access_token, generation = self._oauth.authorization()
        response = self._transport.request(RESOURCE + "/models", token=access_token)
        raw_models = response.get("models")
        if not isinstance(raw_models, list):
            raise ProviderError("invalid_model_catalog", "ChatGPT returned an unsupported model catalog. Update the companion or try again later.", 502)
        models = []
        seen = set()
        for model in raw_models:
            if not isinstance(model, dict) or model.get("visibility") != "list":
                continue
            slug, label = model.get("slug"), model.get("display_name")
            if (not isinstance(slug, str) or not slug or len(slug) > 256
                    or not isinstance(label, str) or not label or len(label) > 256 or slug in seen):
                continue
            models.append({"id": slug, "label": label})
            seen.add(slug)
        with self._lock:
            self._check_generation(generation)
            self._models = models
            self._models_generation = generation
            self._last_error = None
        if not models:
            raise ProviderError("no_models", "This ChatGPT account has no available chat models. Check your account or refresh later.", 403)
        return [dict(model) for model in models]

    def send(self, messages: List[Dict[str, str]], model_id: str, instructions: str = "") -> str:
        """Return a completed response using an explicitly selected live model."""
        return collect_reply(self.stream_reply(messages, model_id, instructions))

    def stream_reply(self, messages, model_id, instructions="", cancellation=None):
        """Yield response deltas followed by completion after provider success."""
        token = cancellation if cancellation is not None else CancellationToken()
        self._require_enabled()
        self._validate_input(messages, model_id, instructions)
        self._check_cancelled(token)
        access_token, generation = self._oauth.authorization()
        with self._lock:
            if (self._models_generation != generation
                    or model_id not in {model["id"] for model in self._models}):
                raise ProviderError("model_selection_required", "Refresh available models and select one before sending.", 400)
        body = {"model": model_id, "input": [dict(message) for message in messages],
                "store": False, "stream": True}
        if instructions:
            body["instructions"] = instructions
        size = 0
        completed = False
        started = time.monotonic()
        expired = threading.Event()
        stream_ref = [None]
        stream_lock = threading.Lock()

        def close_stream():
            with stream_lock:
                stream = stream_ref[0]
            if stream is not None:
                try:
                    stream.close()
                except Exception:
                    pass

        def expire():
            expired.set()
            close_stream()

        def check_state():
            self._check_generation(generation)
            self._check_cancelled(token)
            if expired.is_set() or time.monotonic() - started > 120:
                raise ProviderError("response_timeout", "ChatGPT took too long to finish. Try again when ready.", 504)

        timer = threading.Timer(120, expire)
        timer.daemon = True
        token._set_callback(close_stream)
        timer.start()
        try:
            check_state()
            with self._client_factory(access_token) as client:
                with client.responses.create(**body) as stream:
                    with stream_lock:
                        stream_ref[0] = stream
                    check_state()
                    for event in stream:
                        check_state()
                        kind = getattr(event, "type", "")
                        if kind in {"response.output_text.delta", "response.refusal.delta"}:
                            delta = getattr(event, "delta", "")
                            if not isinstance(delta, str):
                                raise ProviderError("invalid_response", "ChatGPT returned invalid text. Try again later.", 502)
                            size += len(delta.encode("utf-8"))
                            if size > 131072:
                                raise ProviderError("response_too_large", "ChatGPT's response exceeded the companion limit. Ask for a shorter answer.", 502)
                            yield {"type": "delta", "text": delta}
                        elif kind == "response.failed":
                            error = getattr(getattr(event, "response", None), "error", None)
                            raise provider_error(502, {"error": {"code": getattr(error, "code", None)}})
                        elif kind == "response.incomplete":
                            raise ProviderError("response_incomplete", "ChatGPT did not finish the answer. Try again with a shorter question.", 502)
                        elif kind == "error":
                            raise provider_error(502, {"error": {"code": getattr(event, "code", None)}})
                        elif kind == "response.completed":
                            completed = True
                            break
            check_state()
            if not completed:
                raise ProviderError("stream_interrupted", "ChatGPT's connection ended before the answer completed. Try again when ready.", 502)
            if not size:
                raise ProviderError("empty_response", "ChatGPT returned no text. Try another available model or question.", 502)
            yield {"type": "completed"}
        except ProviderError:
            raise
        except Exception as error:
            check_state()
            status = getattr(error, "status_code", None)
            if isinstance(status, int):
                raise provider_error(status, getattr(error, "body", None)) from None
            raise ProviderError("provider_connection_failed", "ChatGPT could not finish the request. Check your connection and try again.", 503) from None
        finally:
            token._set_callback(None)
            timer.cancel()
            with stream_lock:
                stream_ref[0] = None

    @staticmethod
    def _check_cancelled(token):
        if token.cancelled:
            raise ProviderError("response_cancelled", "The response was cancelled.", 499)

    def _require_enabled(self):
        if not self.enabled:
            raise ProviderError("integration_disabled", "Integrated ChatGPT is disabled in this preview. Use the official ChatGPT website or enable the eligible open-source preview.", 403)

    def _check_generation(self, generation):
        if not self._oauth.is_current(generation):
            raise ProviderError("account_changed", "ChatGPT authorization changed during the request. Sign in and try again.", 401)

    @staticmethod
    def _validate_input(messages, model_id, instructions):
        if not isinstance(model_id, str) or not model_id:
            raise ProviderError("model_selection_required", "Select an available ChatGPT model.", 400)
        if not isinstance(instructions, str) or len(instructions) > 65536:
            raise ProviderError("invalid_instructions", "Game context exceeds the companion limit.", 400)
        if not isinstance(messages, list) or not 1 <= len(messages) <= 100:
            raise ProviderError("invalid_messages", "Conversation is empty or too long. Clear chat and try again.", 400)
        total = 0
        for message in messages:
            if (not isinstance(message, dict) or set(message) != {"role", "content"}
                    or message.get("role") not in {"user", "assistant"}
                    or not isinstance(message.get("content"), str) or not message["content"]):
                raise ProviderError("invalid_messages", "Conversation contains an unsupported message.", 400)
            total += len(message["content"])
        if total > 262144:
            raise ProviderError("conversation_too_large", "Conversation exceeds the companion limit. Clear chat and try again.", 400)
