import base64
import hashlib
import json
import math
import os
import re
import secrets
import sys
import tempfile
import threading
import time
import uuid
from dataclasses import dataclass
from pathlib import Path
from typing import Any, Callable, Dict, Mapping, Optional
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode, urlsplit
from urllib.request import HTTPRedirectHandler, Request, build_opener


ISSUER = "https://auth.openai.com"
DISCOVERY_URL = ISSUER + "/.well-known/openid-configuration"
AUTHORIZE_URL = ISSUER + "/api/accounts/authorize"
TOKEN_URL = ISSUER + "/api/accounts/oauth/token"
RESOURCE = "https://api.openai.com/v1"
DIRECT_SCOPE = "chatgpt.tokens.use.direct"
SCOPES = "openid profile email offline_access resource.invoke " + DIRECT_SCOPE
DYNAMIC_CLIENT = "dynamic_agent_client"
USAGE_URL = "https://chatgpt.com/settings/usage"

_ERRORS = {
    "subscription_sharing_user_not_eligible": (403, "This ChatGPT account or workspace cannot use its plan in this app."),
    "subscription_sharing_usage_limit_exceeded": (429, "ChatGPT usage limit reached. Review your app limits in ChatGPT Settings → Usage and try again when usage is available."),
    "subscription_sharing_usage_unavailable": (503, "ChatGPT usage could not be checked. Try again later."),
    "subscription_sharing_unsupported_capability": (400, "ChatGPT rejected a requested capability. Refresh the model list or update the companion."),
    "subscription_sharing_route_not_supported": (403, "ChatGPT plan access is not available on this integration route."),
    "subscription_sharing_invalid_user": (401, "ChatGPT could not validate this account. Sign in again if access was disconnected."),
    "chatpass_v2_scope_not_authorized": (403, "ChatGPT plan permission does not authorize this operation. Check the app permissions in ChatGPT Settings."),
    "chatpass_v2_invalid_authorization_context": (403, "ChatGPT plan permission does not authorize this operation. Check the app permissions in ChatGPT Settings."),
    "subscription_sharing_user_unavailable": (503, "ChatGPT account information is temporarily unavailable. Try again later."),
    "invalid_client": (400, "The saved ChatGPT registration was rejected. Check integration eligibility and registration."),
}
_TERMINAL_REFRESH_ERRORS = {
    "invalid_grant", "invalid_refresh_token", "token_expired", "refresh_token_expired",
    "refresh_token_invalidated", "refresh_token_reused",
}


from ..base import ProviderError
from .credentials import CredentialVault


def provider_error(status: int, body: Any = None) -> ProviderError:
    """Map remote failures to safe actions without reflecting response text."""
    value = body.get("error", {}) if isinstance(body, dict) else {}
    code = value.get("code") if isinstance(value, dict) else value
    if not isinstance(code, str):
        code = ""
    if code in _ERRORS:
        mapped_status, message = _ERRORS[code]
        return ProviderError(code, message, mapped_status)
    if code in _TERMINAL_REFRESH_ERRORS:
        return ProviderError(code, "ChatGPT authorization expired or was revoked. Sign in again.", 401)
    if status == 401:
        return ProviderError("authentication_required", "ChatGPT did not accept this authorization. Check account permissions or sign in again.", 401)
    if status == 403:
        return ProviderError("access_restricted", "ChatGPT access is restricted for this account, region, or integration.", 403)
    if status == 429:
        return ProviderError("usage_limited", "ChatGPT requests are limited. Review ChatGPT Settings → Usage and try again later.", 429)
    if status >= 500:
        return ProviderError("provider_unavailable", "ChatGPT is temporarily unavailable. Try again later.", 503)
    return ProviderError("provider_rejected", "ChatGPT rejected the request. Refresh available models or sign in again.", 400)


class _NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, request, fp, code, message, headers, new_url):
        return None


class HttpTransport:
    """Bounded HTTPS JSON/form transport for fixed provider endpoints."""

    def __init__(self, timeout: float = 20):
        self.timeout = timeout
        self._opener = build_opener(_NoRedirect())

    def request(self, url: str, *, form: Optional[Mapping[str, str]] = None,
                token: Optional[str] = None) -> Dict[str, Any]:
        headers = {"Accept": "application/json"}
        data = None
        if form is not None:
            data = urlencode(form).encode("ascii")
            headers["Content-Type"] = "application/x-www-form-urlencoded"
        if token is not None:
            headers["Authorization"] = "Bearer " + token
        request = Request(url, data=data, headers=headers)
        try:
            with self._opener.open(request, timeout=self.timeout) as response:
                raw = response.read(1024 * 1024 + 1)
                if len(raw) > 1024 * 1024:
                    raise ProviderError("invalid_response", "ChatGPT returned an oversized response.", 502)
                result = json.loads(raw) if raw else {}
                if not isinstance(result, dict):
                    raise ValueError()
                return result
        except HTTPError as error:
            try:
                body = json.loads(error.read(65536))
            except (ValueError, OSError):
                body = None
            finally:
                error.close()
            raise provider_error(error.code, body) from None
        except (URLError, TimeoutError, OSError):
            raise ProviderError("network_error", "Could not reach ChatGPT securely. Check your connection and try again.", 503) from None
        except (ValueError, UnicodeError):
            raise ProviderError("invalid_response", "ChatGPT returned an unreadable response. Try again later.", 502) from None


def _auth_endpoint(value: Any) -> str:
    if not isinstance(value, str):
        raise ProviderError("invalid_discovery", "ChatGPT identity configuration is invalid.", 502)
    parts = urlsplit(value)
    if (parts.scheme != "https" or parts.netloc != "auth.openai.com"
            or parts.fragment or parts.query or not parts.path.startswith("/")):
        raise ProviderError("invalid_discovery", "ChatGPT identity configuration is invalid.", 502)
    return value


class IdentityVerifier:
    """Verify OpenAI ID tokens against discovery and rotating published keys."""

    def __init__(self, transport: HttpTransport):
        self._transport = transport
        self._keys = None

    def __call__(self, token: str, audience: str, nonce: Optional[str]) -> Dict[str, Any]:
        import jwt

        try:
            if self._keys is None:
                metadata = self._transport.request(DISCOVERY_URL)
                if metadata.get("issuer") != ISSUER:
                    raise ProviderError("invalid_discovery", "ChatGPT identity issuer is invalid.", 502)
                self._keys = jwt.PyJWKClient(_auth_endpoint(metadata.get("jwks_uri")), timeout=20)
            key = self._keys.get_signing_key_from_jwt(token)
            identity = jwt.decode(token, key.key, algorithms=["RS256"], audience=audience,
                                  issuer=ISSUER, leeway=5,
                                  options={"require": ["sub", "exp", "iat", "iss", "aud"]})
            subject = identity.get("sub")
            if not isinstance(subject, str) or not subject or len(subject) > 512:
                raise ValueError()
            if nonce is not None:
                actual_nonce = identity.get("nonce")
                if not isinstance(actual_nonce, str) or not secrets.compare_digest(actual_nonce, nonce):
                    raise ValueError()
            audiences = identity["aud"]
            if (isinstance(audiences, list) and len(audiences) > 1) or "azp" in identity:
                if identity.get("azp") != audience:
                    raise ValueError()
            return identity
        except (jwt.PyJWTError, ValueError, TypeError, KeyError):
            raise ProviderError("identity_unverified", "ChatGPT identity could not be verified. Start sign-in again.", 401) from None


def default_metadata_path() -> Path:
    """Return the OS-local registration metadata location; tokens are never stored."""
    if sys.platform == "darwin":
        root = Path.home() / "Library" / "Application Support"
    elif sys.platform == "win32":
        root = Path(os.environ.get("LOCALAPPDATA", str(Path.home() / "AppData" / "Local")))
    else:
        root = Path(os.environ.get("XDG_STATE_HOME", str(Path.home() / ".local" / "state")))
    return root / "GameChatCompanion" / "registration.json"


class RegistrationStore:
    """Persist only a stable host ID and its validated account/client mapping."""

    def __init__(self, path: Optional[Path] = None):
        self.path = Path(path) if path is not None else default_metadata_path()

    def load(self) -> Dict[str, str]:
        try:
            if self.path.is_symlink():
                raise ValueError()
            with self.path.open("r", encoding="utf-8") as handle:
                record = json.loads(handle.read(16384))
            if not isinstance(record, dict) or set(record) - {"host_id", "client_id", "subject", "remember_session"}:
                raise ValueError()
            if "remember_session" in record and not isinstance(record["remember_session"], bool):
                raise ValueError()
            host_id = record["host_id"]
            if not isinstance(host_id, str) or not host_id.startswith("urn:uuid:"):
                raise ValueError()
            identifier = uuid.UUID(host_id[9:])
            if identifier.version != 4 or host_id != "urn:uuid:" + str(identifier):
                raise ValueError()
            if ("client_id" in record) != ("subject" in record):
                raise ValueError()
            if "client_id" in record:
                if not _client_id(record["client_id"]) or not isinstance(record["subject"], str) or not record["subject"]:
                    raise ValueError()
            return record
        except FileNotFoundError:
            record = {"host_id": "urn:uuid:" + str(uuid.uuid4())}
            self.save(record)
            return record
        except (OSError, ValueError, TypeError, KeyError, AttributeError):
            raise ProviderError("registration_unavailable", "Cannot read local ChatGPT registration metadata. Check the companion's data directory.", 500) from None

    def save(self, record: Dict[str, str]) -> None:
        temporary = None
        try:
            self.path.parent.mkdir(parents=True, exist_ok=True, mode=0o700)
            descriptor, temporary = tempfile.mkstemp(prefix=".registration-", dir=str(self.path.parent))
            with os.fdopen(descriptor, "w", encoding="utf-8") as handle:
                if os.name != "nt":
                    os.fchmod(handle.fileno(), 0o600)
                json.dump(record, handle, separators=(",", ":"))
                handle.flush()
                os.fsync(handle.fileno())
            os.replace(temporary, self.path)
        except OSError:
            raise ProviderError("registration_unavailable", "Cannot save local ChatGPT registration metadata. Check the companion's data directory.", 500) from None
        finally:
            if temporary is not None and os.path.exists(temporary):
                os.unlink(temporary)


def _client_id(value: Any) -> bool:
    return isinstance(value, str) and value != DYNAMIC_CLIENT and re.fullmatch(r"[A-Za-z0-9_-]{1,256}", value) is not None


@dataclass(repr=False)
class _Attempt:
    state: str
    nonce: str
    verifier: str
    client_id: str
    subject: Optional[str]
    expires_at: float


@dataclass(repr=False)
class _Tokens:
    access: str
    refresh: Optional[str]
    scopes: frozenset
    expires_at: float
    client_id: str
    subject: str
    account_label: str


class OAuthSession:
    """Single-account ChatGPT credentials with PKCE and optional vault storage."""

    def __init__(self, callback_url: str, *, transport=None, verifier=None,
                 store=None, clock: Callable[[], float] = time.monotonic,
                 wall_clock: Callable[[], float] = time.time, vault=None):
        parsed = urlsplit(callback_url)
        if (parsed.scheme != "http" or parsed.hostname != "127.0.0.1" or not parsed.port
                or parsed.path != "/auth/callback" or parsed.query or parsed.fragment
                or parsed.username or parsed.password):
            raise ValueError("The OAuth callback must use http://127.0.0.1:<port>/auth/callback.")
        self.callback_url = callback_url
        self.transport = transport if transport is not None else HttpTransport()
        self._verify = verifier if verifier is not None else IdentityVerifier(self.transport)
        self._store = store if store is not None else RegistrationStore()
        self._clock = clock
        self._wall_clock = wall_clock
        self._vault = vault if vault is not None else CredentialVault()
        self._remember = False
        self._vault_error = None
        self._lock = threading.RLock()
        self._attempt = None
        self._tokens = None
        self._retry_client = None
        self._generation = 0
        self._restore_session()

    def status(self) -> Dict[str, Any]:
        """Return account UI state without credential material."""
        with self._lock:
            self._expire_attempt()
            return {"authenticated": self._tokens is not None,
                    "planEnabled": self._tokens is not None and DIRECT_SCOPE in self._tokens.scopes,
                    "pending": self._attempt is not None,
                    "accountLabel": self._tokens.account_label if self._tokens else None,
                    "rememberSession": self._remember, "vaultAvailable": self._vault.available,
                    "vaultError": self._vault_error}

    def begin_login(self) -> str:
        """Start a ten-minute sign-in; the caller must already serve the callback."""
        with self._lock:
            record = self._store.load()
            client_id = record.get("client_id") or self._retry_client or DYNAMIC_CLIENT
            attempt = _Attempt(secrets.token_urlsafe(32), secrets.token_urlsafe(32),
                               secrets.token_urlsafe(64), client_id, record.get("subject"),
                               self._clock() + 600)
            self._attempt = attempt
            challenge = base64.urlsafe_b64encode(hashlib.sha256(attempt.verifier.encode("ascii")).digest()).rstrip(b"=").decode("ascii")
            parameters = {"client_id": client_id, "ext_agent_host_id": record["host_id"],
                          "response_type": "code", "redirect_uri": self.callback_url,
                          "scope": SCOPES, "resource": RESOURCE, "state": attempt.state,
                          "nonce": attempt.nonce, "code_challenge_method": "S256",
                          "code_challenge": challenge}
            if client_id == DYNAMIC_CLIENT:
                parameters["agent_name_hint"] = "Game Chat Companion"
            return AUTHORIZE_URL + "?" + urlencode(parameters)

    def handle_callback(self, query: Mapping[str, str]) -> None:
        """Consume one verified callback, replacing credentials only after validation."""
        with self._lock:
            self._expire_attempt()
            attempt = self._attempt
            state = query.get("state")
            if attempt is None or not isinstance(state, str) or not secrets.compare_digest(state, attempt.state):
                raise ProviderError("invalid_state", "Sign-in expired or could not be verified. Start sign-in again.", 401)
            self._attempt = None
            if "error" in query:
                raise ProviderError("sign_in_declined", "ChatGPT sign-in was not completed. Continue with ChatGPT to try again.", 400)
            code = query.get("code")
            client_id = query.get("client_id", attempt.client_id)
            if (not isinstance(code, str) or not code or len(code) > 8192
                    or not _client_id(client_id)
                    or (attempt.client_id != DYNAMIC_CLIENT and client_id != attempt.client_id)):
                raise ProviderError("invalid_callback", "ChatGPT registration was incomplete. Start sign-in again.", 400)
            self._retry_client = client_id
            response = self.transport.request(TOKEN_URL, form={
                "grant_type": "authorization_code", "client_id": client_id,
                "code": code, "code_verifier": attempt.verifier,
                "redirect_uri": self.callback_url, "resource": RESOURCE,
            })
            identity = self._identity(response, client_id, attempt.nonce)
            if attempt.subject is not None and identity["sub"] != attempt.subject:
                raise ProviderError("account_mismatch", "ChatGPT returned a different account. Sign in with the registered account.", 401)
            tokens = self._parse_tokens(response, client_id, identity)
            record = self._store.load()
            record.update(client_id=client_id, subject=identity["sub"])
            self._store.save(record)
            self._tokens = tokens
            self._retry_client = None
            self._generation += 1
            self._persist_tokens()

    def authorization(self):
        """Return a fresh in-process bearer token and account generation for inference."""
        with self._lock:
            if self._tokens is None:
                raise ProviderError("sign_in_required", "Continue with ChatGPT before sending a message.", 401)
            if DIRECT_SCOPE not in self._tokens.scopes:
                raise ProviderError("plan_permission_required", "Enable ChatGPT plan usage for this app in ChatGPT Settings, then sign in again.", 403)
            if self._tokens.expires_at - self._clock() <= 60:
                self._refresh()
            if DIRECT_SCOPE not in self._tokens.scopes:
                raise ProviderError("plan_permission_required", "ChatGPT plan permission is missing. Check app permissions and sign in again.", 403)
            return self._tokens.access, self._generation

    def is_current(self, generation: int) -> bool:
        """Whether an in-flight operation still belongs to the active authorization."""
        with self._lock:
            return self._tokens is not None and self._generation == generation

    def logout(self) -> Dict[str, Any]:
        """Clear tokens and attempt remote revocation; retain non-secret registration."""
        with self._lock:
            tokens = self._tokens
            self._tokens = None
            self._attempt = None
            self._generation += 1
            vault_removed = self._remove_session() if self._remember else True
        confirmed = tokens is None
        if tokens is not None and tokens.refresh:
            try:
                metadata = self.transport.request(DISCOVERY_URL)
                if metadata.get("issuer") != ISSUER:
                    raise ProviderError("invalid_discovery", "ChatGPT identity issuer is invalid.", 502)
                endpoint = _auth_endpoint(metadata.get("revocation_endpoint"))
                self.transport.request(endpoint, form={"token": tokens.refresh,
                    "token_type_hint": "refresh_token", "client_id": tokens.client_id})
                confirmed = True
            except ProviderError:
                confirmed = False
        message = "Signed out." if confirmed else "Signed out locally. Remote revocation was not confirmed; disconnect this app in ChatGPT Settings."
        if not vault_removed:
            message += " Saved credentials could not be removed from the system vault; unlock it and remove them."
        return {"remoteRevocationConfirmed": bool(confirmed), "message": message}

    def set_remember_session(self, enabled: bool):
        """Opt in to or remove OS-vault session persistence."""
        if not isinstance(enabled, bool):
            raise ProviderError("invalid_request", "Choose whether to remember the session.", 400)
        with self._lock:
            if enabled:
                if not self._vault.available:
                    self._vault_error = "The system credential vault is unavailable. Unlock or enable it, then try again."
                    raise ProviderError("vault_unavailable", self._vault_error, 503)
                try:
                    if self._tokens:
                        self._vault.save(self._session_record(self._tokens))
                    else:
                        self._vault.delete()
                except ProviderError as error:
                    self._vault_error = error.message
                    raise
                record = self._store.load()
                record["remember_session"] = True
                try:
                    self._store.save(record)
                except ProviderError:
                    if self._tokens:
                        self._vault.delete()
                    raise
                self._remember = True
                self._vault_error = None
            else:
                record = self._store.load()
                record.pop("remember_session", None)
                self._store.save(record)
                self._remember = False
                try:
                    self._vault.delete()
                except ProviderError as error:
                    self._vault_error = error.message
                    raise
                self._vault_error = None
            return self.status()

    def _session_record(self, tokens):
        return {"version": 1, "access": tokens.access, "refresh": tokens.refresh,
                "scopes": sorted(tokens.scopes), "expires_at": self._wall_clock() + max(0, tokens.expires_at - self._clock()),
                "client_id": tokens.client_id, "subject": tokens.subject, "account_label": tokens.account_label}

    def _restore_session(self):
        try:
            registration = self._store.load()
            if not registration.get("remember_session", False):
                return
            self._remember = True
            record = self._vault.load()
            if record is None:
                return
            if (not isinstance(record, dict) or set(record) != {"version", "access", "refresh", "scopes", "expires_at", "client_id", "subject", "account_label"}
                    or record["version"] != 1 or not _client_id(record["client_id"])
                    or record["client_id"] != registration.get("client_id") or record["subject"] != registration.get("subject")
                    or not isinstance(record["subject"], str) or not record["subject"]
                    or not isinstance(record["account_label"], str) or len(record["account_label"]) > 256
                    or not isinstance(record["scopes"], list) or not all(isinstance(scope, str) and scope for scope in record["scopes"])
                    or not isinstance(record["access"], str) or not record["access"] or len(record["access"]) > 32768
                    or any(char.isspace() for char in record["access"])
                    or (record["refresh"] is not None and (not isinstance(record["refresh"], str) or not record["refresh"]))
                    or isinstance(record["expires_at"], bool) or not isinstance(record["expires_at"], (int, float))
                    or not math.isfinite(record["expires_at"])):
                raise ValueError()
            remaining = record["expires_at"] - self._wall_clock()
            if remaining <= 0 and not record["refresh"]:
                self._remove_session()
                return
            self._tokens = _Tokens(record["access"], record["refresh"], frozenset(record["scopes"]),
                                   self._clock() + max(0, remaining), record["client_id"], record["subject"], record["account_label"])
            self._generation += 1
        except ProviderError as error:
            self._vault_error = error.message
        except (ValueError, TypeError, KeyError, OverflowError):
            self._vault_error = "Stored ChatGPT credentials are invalid. Remove the saved session and sign in again."

    def _remove_session(self):
        try:
            self._vault.delete()
            return True
        except ProviderError as error:
            self._vault_error = error.message
            record = self._store.load()
            record.pop("remember_session", None)
            self._store.save(record)
            self._remember = False
            return False

    def _persist_tokens(self):
        if self._remember:
            try:
                self._vault.save(self._session_record(self._tokens))
                self._vault_error = None
            except ProviderError as error:
                self._vault_error = error.message
                self._remove_session()
                record = self._store.load()
                record.pop("remember_session", None)
                self._store.save(record)
                self._remember = False

    def _expire_attempt(self):
        if self._attempt is not None and self._attempt.expires_at <= self._clock():
            self._attempt = None

    def _identity(self, response, client_id, nonce):
        token = response.get("id_token")
        if not isinstance(token, str) or not token:
            raise ProviderError("identity_missing", "ChatGPT did not return a verifiable identity. Sign in again.", 401)
        return self._verify(token, client_id, nonce)

    def _parse_tokens(self, response, client_id, identity, previous=None):
        access = response.get("access_token")
        refresh = response.get("refresh_token", previous.refresh if previous else None)
        scope = response.get("scope")
        scopes = frozenset(scope.split()) if isinstance(scope, str) else (previous.scopes if previous else frozenset())
        expires = response.get("expires_in")
        if (not isinstance(access, str) or not access or len(access) > 32768
                or any(character.isspace() for character in access)
                or (refresh is not None and (not isinstance(refresh, str) or not refresh))
                or str(response.get("token_type", "")).lower() != "bearer"
                or isinstance(expires, bool) or not isinstance(expires, (int, float))
                or not math.isfinite(expires) or expires <= 0):
            raise ProviderError("invalid_token_response", "ChatGPT returned invalid authorization data. Sign in again.", 502)
        label = identity.get("email") or identity.get("name") or "ChatGPT account"
        if not isinstance(label, str) or len(label) > 256:
            label = "ChatGPT account"
        return _Tokens(access, refresh, scopes, self._clock() + expires, client_id, identity["sub"], label)

    def _refresh(self):
        previous = self._tokens
        if not previous.refresh:
            self._tokens = None
            self._generation += 1
            if self._remember:
                self._remove_session()
            raise ProviderError("sign_in_required", "ChatGPT authorization expired. Sign in again.", 401)
        try:
            response = self.transport.request(TOKEN_URL, form={"grant_type": "refresh_token",
                "client_id": previous.client_id, "refresh_token": previous.refresh, "resource": RESOURCE})
            identity = {"sub": previous.subject, "email": previous.account_label}
            if "id_token" in response:
                identity = self._identity(response, previous.client_id, None)
                if identity["sub"] != previous.subject:
                    raise ProviderError("account_mismatch", "ChatGPT refresh returned a different account. Sign in again.", 401)
            self._tokens = self._parse_tokens(response, previous.client_id, identity, previous)
            self._persist_tokens()
        except ProviderError as error:
            if error.code in _TERMINAL_REFRESH_ERRORS or error.code == "account_mismatch":
                self._tokens = None
                self._generation += 1
                if self._remember:
                    self._remove_session()
            raise
