import base64
import hashlib
import json
import os
import tempfile
import time
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import Mock
from urllib.parse import parse_qs, urlsplit

import jwt
from cryptography.hazmat.primitives.asymmetric import rsa

from game_chat_companion.oauth import (
    DIRECT_SCOPE, DISCOVERY_URL, DYNAMIC_CLIENT, ISSUER, RESOURCE, TOKEN_URL,
    IdentityVerifier, OAuthSession, ProviderError, RegistrationStore,
)


class OAuthTests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.path = Path(self.directory.name) / "registration.json"
        self.store = RegistrationStore(self.path)
        self.now = 1000
        self.transport = Mock()
        self.verifier = Mock(return_value={"sub": "account-one", "email": "gamer@example.test"})
        self.auth = OAuthSession("http://127.0.0.1:47653/auth/callback", transport=self.transport,
                                 verifier=self.verifier, store=self.store, clock=lambda: self.now)

    @staticmethod
    def token_response(**changes):
        response = {"access_token": "private-access", "refresh_token": "private-refresh",
                    "id_token": "private-identity", "scope": "openid " + DIRECT_SCOPE,
                    "token_type": "Bearer", "expires_in": 3600}
        response.update(changes)
        return response

    def login(self, **changes):
        query = parse_qs(urlsplit(self.auth.begin_login()).query)
        self.transport.request.return_value = self.token_response(**changes)
        callback = {"state": query["state"][0], "code": "private-code", "client_id": "issued-client"}
        self.auth.handle_callback(callback)
        return query, callback

    def test_registration_pkce_identity_binding_and_no_token_persistence(self):
        query, callback = self.login()
        form = self.transport.request.call_args.kwargs["form"]
        expected_challenge = base64.urlsafe_b64encode(hashlib.sha256(form["code_verifier"].encode()).digest()).rstrip(b"=").decode()
        self.assertEqual(query["code_challenge"], [expected_challenge])
        self.assertEqual(query["client_id"], [DYNAMIC_CLIENT])
        self.assertEqual(form["client_id"], "issued-client")
        self.assertEqual(form["redirect_uri"], query["redirect_uri"][0])
        self.assertEqual(form["resource"], RESOURCE)
        self.assertNotIn("client_secret", form)
        self.assertNotIn("id_token_hint", query)
        self.verifier.assert_called_once_with("private-identity", "issued-client", query["nonce"][0])
        record = json.loads(self.path.read_text())
        self.assertEqual(set(record), {"host_id", "client_id", "subject"})
        self.assertNotIn("private-", self.path.read_text())
        self.assertNotIn("gamer@", self.path.read_text())
        if os.name != "nt":
            self.assertEqual(self.path.stat().st_mode & 0o777, 0o600)
        with self.assertRaises(ProviderError) as error:
            self.auth.handle_callback(callback)
        self.assertEqual(error.exception.code, "invalid_state")
        returning = parse_qs(urlsplit(self.auth.begin_login()).query)
        self.assertEqual(returning["client_id"], ["issued-client"])
        self.assertEqual(returning["ext_agent_host_id"], query["ext_agent_host_id"])
        self.assertNotIn("agent_name_hint", returning)

    def test_bad_state_expiry_and_decline_never_exchange_a_code(self):
        for scenario in ("mismatch", "expired", "declined", "missing_client"):
            with self.subTest(scenario=scenario):
                query = parse_qs(urlsplit(self.auth.begin_login()).query)
                callback = {"state": query["state"][0], "code": "secret", "client_id": "issued-client"}
                if scenario == "mismatch":
                    callback["state"] = "foreign-state"
                elif scenario == "expired":
                    self.now += 601
                elif scenario == "declined":
                    callback["error"] = "access_denied"
                else:
                    callback.pop("client_id")
                with self.assertRaises(ProviderError):
                    self.auth.handle_callback(callback)
                self.transport.request.assert_not_called()

    def test_returning_identity_and_client_cannot_replace_another_account(self):
        self.login()
        for scenario in ("client", "identity"):
            with self.subTest(scenario=scenario):
                query = parse_qs(urlsplit(self.auth.begin_login()).query)
                callback = {"state": query["state"][0], "code": "new-code", "client_id": "issued-client"}
                if scenario == "client":
                    callback["client_id"] = "other-client"
                else:
                    self.verifier.return_value = {"sub": "other-account"}
                with self.assertRaises(ProviderError):
                    self.auth.handle_callback(callback)
                self.assertEqual(self.auth.authorization()[0], "private-access")
                self.assertEqual(json.loads(self.path.read_text())["subject"], "account-one")

    def test_unrelated_callback_does_not_cancel_legitimate_pending_sign_in(self):
        query = parse_qs(urlsplit(self.auth.begin_login()).query)
        with self.assertRaises(ProviderError):
            self.auth.handle_callback({"state": "unrelated", "code": "malicious"})
        self.assertTrue(self.auth.status()["pending"])
        self.transport.request.return_value = self.token_response()
        self.auth.handle_callback({"state": query["state"][0], "code": "real-code", "client_id": "issued-client"})
        self.assertTrue(self.auth.status()["authenticated"])

    def test_signed_identity_without_plan_scope_cannot_send(self):
        self.login(scope="openid profile")
        self.assertTrue(self.auth.status()["authenticated"])
        self.assertFalse(self.auth.status()["planEnabled"])
        with self.assertRaises(ProviderError) as error:
            self.auth.authorization()
        self.assertEqual(error.exception.code, "plan_permission_required")

    def test_refresh_rotation_uses_latest_token_and_preserves_scopes(self):
        self.login(expires_in=65)
        self.now += 10
        self.transport.request.return_value = {"access_token": "next-access", "refresh_token": "next-refresh",
            "token_type": "Bearer", "expires_in": 65}
        self.assertEqual(self.auth.authorization()[0], "next-access")
        self.assertEqual(self.transport.request.call_args.args[0], TOKEN_URL)
        self.assertEqual(self.transport.request.call_args.kwargs["form"], {
            "grant_type": "refresh_token", "client_id": "issued-client",
            "refresh_token": "private-refresh", "resource": RESOURCE})
        self.now += 10
        self.auth.authorization()
        self.assertEqual(self.transport.request.call_args.kwargs["form"]["refresh_token"], "next-refresh")

    def test_transient_refresh_preserves_session_but_revoked_refresh_clears_it(self):
        self.login(expires_in=1)
        self.transport.request.side_effect = ProviderError("network_error", "Offline", 503)
        with self.assertRaises(ProviderError):
            self.auth.authorization()
        self.assertTrue(self.auth.status()["authenticated"])
        self.transport.request.side_effect = ProviderError("invalid_grant", "Revoked", 401)
        with self.assertRaises(ProviderError):
            self.auth.authorization()
        self.assertFalse(self.auth.status()["authenticated"])
        self.assertEqual(json.loads(self.path.read_text())["client_id"], "issued-client")

    def test_logout_revokes_and_clears_even_when_network_fails(self):
        for failed in (False, True):
            with self.subTest(failed=failed):
                self.transport.request.side_effect = None
                self.login()
                self.transport.request.reset_mock()
                if failed:
                    self.transport.request.side_effect = ProviderError("network_error", "Offline", 503)
                else:
                    self.transport.request.side_effect = [{"issuer": ISSUER, "revocation_endpoint": ISSUER + "/oauth/revoke"}, {}]
                result = self.auth.logout()
                self.assertFalse(self.auth.status()["authenticated"])
                self.assertEqual(result["remoteRevocationConfirmed"], not failed)
                self.assertEqual(json.loads(self.path.read_text())["client_id"], "issued-client")
                if failed:
                    self.assertIn("disconnect", result["message"])
                else:
                    self.assertEqual(self.transport.request.call_args.kwargs["form"], {
                        "token": "private-refresh", "token_type_hint": "refresh_token", "client_id": "issued-client"})

    def test_discovery_cannot_redirect_refresh_token_to_another_origin(self):
        self.login()
        self.transport.request.reset_mock()
        self.transport.request.return_value = {"issuer": ISSUER, "revocation_endpoint": "https://attacker.example/revoke"}
        self.assertFalse(self.auth.logout()["remoteRevocationConfirmed"])
        self.transport.request.assert_called_once_with(DISCOVERY_URL)

    def test_logout_without_refresh_token_reports_remote_revocation_unconfirmed(self):
        self.login(refresh_token=None)
        self.assertFalse(self.auth.logout()["remoteRevocationConfirmed"])
        self.assertFalse(self.auth.status()["authenticated"])

    def test_metadata_requires_canonical_uuid4_host_id(self):
        for host_id in ("560586a1-9cbb-4c2b-a738-c4a822ea0fa3", "urn:uuid:00000000-0000-0000-0000-000000000000"):
            with self.subTest(host_id=host_id):
                self.path.write_text(json.dumps({"host_id": host_id}))
                with self.assertRaises(ProviderError):
                    self.store.load()


class IdentityVerificationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.key = rsa.generate_private_key(public_exponent=65537, key_size=2048)
        cls.other_key = rsa.generate_private_key(public_exponent=65537, key_size=2048)

    def test_real_signature_issuer_audience_expiry_and_nonce_validation(self):
        verifier = IdentityVerifier(Mock())
        verifier._keys = Mock()
        verifier._keys.get_signing_key_from_jwt.return_value = SimpleNamespace(key=self.key.public_key())
        claims = {"sub": "subject", "iss": ISSUER, "aud": "issued-client", "iat": int(time.time()),
                  "exp": int(time.time()) + 600, "nonce": "expected-nonce"}
        valid = jwt.encode(claims, self.key, algorithm="RS256")
        self.assertEqual(verifier(valid, "issued-client", "expected-nonce")["sub"], "subject")
        for scenario in ("signature", "issuer", "audience", "expiry", "nonce", "missing_subject", "algorithm"):
            with self.subTest(scenario=scenario):
                modified = dict(claims)
                key = self.key
                algorithm = "RS256"
                if scenario == "signature":
                    key = self.other_key
                elif scenario == "issuer":
                    modified["iss"] = "https://attacker.example"
                elif scenario == "audience":
                    modified["aud"] = "another-client"
                elif scenario == "expiry":
                    modified["exp"] = int(time.time()) - 60
                elif scenario == "nonce":
                    modified["nonce"] = "wrong-nonce"
                elif scenario == "missing_subject":
                    modified.pop("sub")
                else:
                    key, algorithm = "not-a-public-key-long-enough-for-hmac", "HS256"
                token = jwt.encode(modified, key, algorithm=algorithm)
                with self.assertRaises(ProviderError) as error:
                    verifier(token, "issued-client", "expected-nonce")
                self.assertEqual(error.exception.code, "identity_unverified")
                self.assertNotIn(token, str(error.exception))


if __name__ == "__main__":
    unittest.main()
