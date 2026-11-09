"""Optional OS credential vault for ChatGPT account sessions."""

import json
import sys

from ..base import ProviderError


class CredentialVault:
    """Store a single session only in the platform's supported credential vault."""

    SERVICE = "game-chat-companion.chatgpt"
    ACCOUNT = "session"
    BACKENDS = {
        "darwin": ("keyring.backends.macOS", "Keyring"),
        "win32": ("keyring.backends.Windows", "WinVaultKeyring"),
        "linux": ("keyring.backends.SecretService", "Keyring"),
    }

    def _backend(self):
        try:
            import keyring
            backend = keyring.get_keyring()
            expected = self.BACKENDS.get(sys.platform)
            if expected != (type(backend).__module__, type(backend).__name__):
                raise ValueError()
            return backend
        except Exception:
            raise ProviderError("vault_unavailable", "The system credential vault is unavailable. Unlock or enable it, then try again.", 503) from None

    @property
    def available(self):
        try:
            self._backend()
            return True
        except ProviderError:
            return False

    def load(self):
        try:
            value = self._backend().get_password(self.SERVICE, self.ACCOUNT)
            if value is None:
                return None
            if not isinstance(value, str) or len(value) > 131072:
                raise ValueError()
            return json.loads(value)
        except ProviderError:
            raise
        except Exception:
            raise ProviderError("vault_unavailable", "Cannot read the system credential vault. Unlock it and try again.", 503) from None

    def save(self, record):
        try:
            self._backend().set_password(self.SERVICE, self.ACCOUNT, json.dumps(record, separators=(",", ":")))
        except ProviderError:
            raise
        except Exception:
            raise ProviderError("vault_unavailable", "Cannot save to the system credential vault. Unlock it and try again.", 503) from None

    def delete(self):
        try:
            backend = self._backend()
            if backend.get_password(self.SERVICE, self.ACCOUNT) is not None:
                backend.delete_password(self.SERVICE, self.ACCOUNT)
        except ProviderError:
            raise
        except Exception:
            raise ProviderError("vault_unavailable", "Cannot remove credentials from the system vault. Unlock it and try again.", 503) from None
