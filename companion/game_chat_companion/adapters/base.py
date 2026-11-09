from copy import deepcopy
import threading
from typing import Any, Dict, Iterator, List, Literal, Mapping, Optional, Protocol, TypedDict, Union


class DeltaEvent(TypedDict):
    type: Literal["delta"]
    text: str


class CompletedEvent(TypedDict):
    type: Literal["completed"]


StreamEvent = Union[DeltaEvent, CompletedEvent]


class ProviderError(Exception):
    """A credential-free, user-visible provider failure."""

    def __init__(self, code: str, message: str, status: int = 400):
        super().__init__(message)
        self.code = code
        self.message = message
        self.status = status


class CancellationToken:
    """Request cancellation of a single provider response."""

    def __init__(self):
        self._lock = threading.Lock()
        self._cancelled = False
        self._callback = None

    @property
    def cancelled(self):
        with self._lock:
            return self._cancelled

    def cancel(self):
        with self._lock:
            if self._cancelled:
                return
            self._cancelled = True
            callback = self._callback
        if callback:
            callback()

    def _set_callback(self, callback):
        with self._lock:
            self._callback = callback
            cancelled = self._cancelled
        if callback and cancelled:
            callback()


def collect_reply(events):
    parts = []
    completed = False
    for event in events:
        if completed or not isinstance(event, dict):
            raise ProviderError("invalid_response", "The provider returned an invalid response.", 502)
        if event.get("type") == "delta" and set(event) == {"type", "text"} and isinstance(event["text"], str):
            parts.append(event["text"])
        elif event == {"type": "completed"}:
            completed = True
        else:
            raise ProviderError("invalid_response", "The provider returned an invalid response.", 502)
    if not completed:
        raise ProviderError("stream_interrupted", "The provider connection ended before the response completed.", 502)
    return "".join(parts)


class ProviderAdapter(Protocol):
    """Operations implemented by each provider adapter."""

    descriptor: Dict[str, Any]

    def status(self) -> Dict[str, Any]: ...
    def begin_login(self) -> str: ...
    def handle_callback(self, query: Mapping[str, str]) -> None: ...
    def logout(self) -> Dict[str, Any]: ...
    def list_models(self) -> List[Dict[str, str]]: ...
    def stream_reply(self, messages: List[Dict[str, str]], model_id: str, instructions: str = "",
                     cancellation: Optional[CancellationToken] = None) -> Iterator[StreamEvent]: ...
    def send(self, messages: List[Dict[str, str]], model_id: str, instructions: str = "") -> str: ...


class WebsiteAdapter:
    def __init__(self, descriptor):
        self.descriptor = descriptor

    def status(self):
        return {**deepcopy(self.descriptor), "mode": "website" if self.descriptor["site"] else "unconfigured",
                "enabled": bool(self.descriptor["site"]), "authenticated": False, "models": []}

    def _unavailable(self):
        raise ProviderError("integration_unavailable", f"{self.descriptor['label']} integration is not available.", 403)

    def begin_login(self):
        return self._unavailable()

    def handle_callback(self, query):
        return self._unavailable()

    def logout(self):
        return self._unavailable()

    def list_models(self):
        return self._unavailable()

    def set_remember_session(self, enabled):
        return self._unavailable()

    def stream_reply(self, messages, model_id, instructions="", cancellation=None):
        return self._unavailable()

    def send(self, messages, model_id, instructions=""):
        return self._unavailable()
