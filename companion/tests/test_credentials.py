import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import Mock, patch
from urllib.parse import parse_qs, urlsplit

from game_chat_companion.adapters.base import ProviderError, collect_reply
from game_chat_companion.adapters.chatgpt.credentials import CredentialVault
from game_chat_companion.oauth import DIRECT_SCOPE, OAuthSession, RegistrationStore


class FakeVault:
    def __init__(self):
        self.available = True
        self.record = None
        self.fail_save = False
        self.fail_delete = False

    def load(self):
        return self.record

    def save(self, record):
        if self.fail_save:
            raise ProviderError("vault_unavailable", "Vault locked.", 503)
        self.record = dict(record)

    def delete(self):
        if self.fail_delete:
            raise ProviderError("vault_unavailable", "Vault locked.", 503)
        self.record = None


class CredentialTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.store = RegistrationStore(Path(directory.name) / "registration.json")
        self.vault = FakeVault()
        self.transport = Mock()
        self.clock = [1000]
        self.wall = [10000]
        self.auth = self.session()

    def session(self):
        return OAuthSession("http://127.0.0.1:47653/auth/callback", store=self.store,
                            transport=self.transport, vault=self.vault,
                            verifier=lambda *args: {"sub": "account", "email": "person@example.test"},
                            clock=lambda: self.clock[0], wall_clock=lambda: self.wall[0])

    def login(self):
        state = parse_qs(urlsplit(self.auth.begin_login()).query)["state"][0]
        self.transport.request.return_value = {"access_token": "access", "refresh_token": "refresh",
            "id_token": "identity", "scope": DIRECT_SCOPE, "token_type": "Bearer", "expires_in": 100}
        self.auth.handle_callback({"state": state, "code": "code", "client_id": "client"})

    def test_opt_in_restore_rotation_and_logout(self):
        self.login()
        self.assertIsNone(self.vault.record)
        self.auth.set_remember_session(True)
        self.assertEqual(self.vault.record["expires_at"], 10100)
        self.clock[0], self.wall[0] = 5, 10050
        restored = self.session()
        self.transport.request.return_value = {"access_token": "next", "refresh_token": "rotated",
                                               "token_type": "Bearer", "expires_in": 100}
        self.assertEqual(restored.authorization()[0], "next")
        self.assertEqual(self.vault.record["refresh"], "rotated")
        self.transport.request.side_effect = ProviderError("network_error", "Offline", 503)
        self.assertFalse(restored.logout()["remoteRevocationConfirmed"])
        self.assertIsNone(self.vault.record)
        self.assertFalse(self.session().status()["authenticated"])
        self.assertNotIn("access", self.store.path.read_text())

    def test_revoked_session_and_save_failure_remove_old_token(self):
        self.login()
        self.auth.set_remember_session(True)
        self.clock[0] += 50
        self.transport.request.side_effect = ProviderError("invalid_grant", "Revoked", 401)
        with self.assertRaises(ProviderError):
            self.auth.authorization()
        self.assertIsNone(self.vault.record)
        self.transport.request.side_effect = None
        self.login()
        self.vault.fail_save = True
        self.clock[0] += 50
        self.transport.request.return_value = {"access_token": "next", "refresh_token": "rotated",
                                               "token_type": "Bearer", "expires_in": 100}
        self.assertEqual(self.auth.authorization()[0], "next")
        self.assertIsNone(self.vault.record)
        self.assertFalse(self.auth.status()["rememberSession"])
        self.assertEqual(self.auth.status()["vaultError"], "Vault locked.")
        self.assertFalse(self.session().status()["authenticated"])

    def test_rejects_mismatched_registration_and_unavailable_vault(self):
        self.login()
        self.auth.set_remember_session(True)
        self.vault.record["subject"] = "other"
        restored = self.session()
        self.assertFalse(restored.status()["authenticated"])
        self.assertTrue(restored.status()["vaultError"])
        self.vault.available = False
        with self.assertRaises(ProviderError):
            restored.set_remember_session(True)

    def test_logout_with_locked_vault_disables_restore_and_reports_failure(self):
        self.login()
        self.auth.set_remember_session(True)
        self.vault.fail_delete = True
        self.transport.request.side_effect = ProviderError("network_error", "Offline", 503)
        result = self.auth.logout()
        self.assertIn("could not be removed", result["message"])
        self.assertFalse(self.auth.status()["rememberSession"])
        self.assertEqual(self.auth.status()["vaultError"], "Vault locked.")
        self.assertFalse(self.session().status()["authenticated"])

    def test_reenable_after_failed_removal_cannot_restore_old_session(self):
        self.login()
        self.auth.set_remember_session(True)
        self.vault.fail_delete = True
        self.transport.request.side_effect = ProviderError("network_error", "Offline", 503)
        self.auth.logout()
        with self.assertRaises(ProviderError):
            self.auth.set_remember_session(True)
        self.assertFalse(self.session().status()["authenticated"])
        self.vault.fail_delete = False
        self.auth.set_remember_session(True)
        self.assertIsNone(self.vault.record)
        self.assertFalse(self.session().status()["authenticated"])

    def test_backend_allowlist_rejects_plaintext_and_chained_backends(self):
        fake_keyring = Mock()
        fake_keyring.get_keyring.return_value = object()
        with patch.dict(sys.modules, {"keyring": fake_keyring}):
            self.assertFalse(CredentialVault().available)
            with self.assertRaises(ProviderError):
                CredentialVault().save({"access": "secret"})

    def test_vault_backend_errors_are_sanitized(self):
        backend = Mock()
        backend.get_password.side_effect = RuntimeError("private credential")
        backend.set_password.side_effect = RuntimeError("private credential")
        vault = CredentialVault()
        with patch.object(vault, "_backend", return_value=backend):
            for operation in (vault.load, lambda: vault.save({"access": "secret"}), vault.delete):
                with self.subTest(operation=operation), self.assertRaises(ProviderError) as error:
                    operation()
                self.assertEqual(error.exception.code, "vault_unavailable")
                self.assertNotIn("private", str(error.exception))
                self.assertNotIn("secret", str(error.exception))

    def test_collector_rejects_partial_and_post_completion_events(self):
        for events in ([{"type": "delta", "text": "partial"}],
                       [{"type": "completed"}, {"type": "delta", "text": "late"}],
                       [{"type": "delta", "text": 1}]):
            with self.subTest(events=events), self.assertRaises(ProviderError):
                collect_reply(iter(events))


if __name__ == "__main__":
    unittest.main()
