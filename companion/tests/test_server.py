import copy
import http.client
import json
import threading
import unittest
from concurrent.futures import ThreadPoolExecutor
from urllib.parse import parse_qs, urlsplit

from game_chat_companion.server import CompanionServer, MAX_BODY, MAX_HISTORY_BYTES


CONFIGURATION = {
    "protocolVersion": 1,
    "gameId": "example.adventure",
    "displayName": "Example Adventure",
    "guidance": "Explain the mechanics without spoilers.",
    "allowedProviders": ["chatgpt", "claude"],
    "locale": "en",
    "state": {"location": "Harbor", "quest": "Find the old lighthouse"},
}


class FakeProvider:
    def __init__(self):
        self.calls = []
        self.reply = "Try speaking to the harbor keeper."
        self.started = threading.Event()
        self.release = threading.Event()
        self.release.set()
        self.authenticated = True
        self.callback = None

    def status(self):
        return {"chatgpt": {"id": "chatgpt", "label": "ChatGPT", "site": "https://chatgpt.com", "mode": "integrated", "enabled": True,
                            "authenticated": self.authenticated,
                            "models": [{"id": "account-model", "label": "Account model"}]},
                "claude": {"id": "claude", "label": "Claude", "site": "https://claude.ai", "mode": "website", "enabled": False, "authenticated": False}}

    def send(self, messages, model_id, instructions="", provider_id="chatgpt"):
        self.calls.append((messages, model_id, instructions))
        self.started.set()
        if not self.release.wait(3):
            raise RuntimeError("Test provider was not released")
        return self.reply

    def stream_reply(self, messages, model_id, instructions="", provider_id="chatgpt", cancellation=None):
        self.calls.append((messages, model_id, instructions))
        yield {"type": "delta", "text": "Partial"}
        self.started.set()
        self.release.wait(3)
        if cancellation.cancelled:
            return
        yield {"type": "delta", "text": " reply"}
        yield {"type": "completed"}

    def begin_login(self, provider_id="chatgpt"):
        return "https://auth.example.test/authorize?state=test-state"

    def handle_callback(self, values):
        self.callback = values

    def list_models(self, provider_id="chatgpt"):
        return self.status()["chatgpt"]["models"]

    def set_remember_session(self, enabled, provider_id="chatgpt"):
        self.remembered = (enabled, provider_id)
        return {"rememberSession": enabled}

    def logout(self, provider_id="chatgpt"):
        self.authenticated = False
        return {"remoteRevocationConfirmed": True, "message": "Signed out."}


class ServerTests(unittest.TestCase):
    def setUp(self):
        self.opened = []
        self.provider = FakeProvider()
        self.server = CompanionServer(("127.0.0.1", 0), self.provider, self.open_browser)
        self.thread = threading.Thread(target=self.server.serve_forever, kwargs={"poll_interval": 0.01}, daemon=True)
        self.thread.start()
        status, session, _ = self.request("POST", "/v1/game-sessions", CONFIGURATION)
        self.assertEqual(status, 201)
        self.session_id = session["sessionId"]
        self.update_token = session["updateToken"]
        self.game_path = "/v1/game-sessions/" + self.session_id
        self.ui_path = "/v1/ui/" + self.session_id
        self.ui_token = self.server.sessions[self.session_id].ui_token

    def tearDown(self):
        self.provider.release.set()
        self.server.shutdown()
        self.server.server_close()
        self.thread.join(2)

    def open_browser(self, url):
        self.opened.append(url)
        return True

    def request(self, method, path, data=None, token=None, origin=None, headers=None, raw=None):
        request_headers = dict(headers or {})
        if data is not None:
            raw = json.dumps(data).encode("utf-8")
            request_headers.setdefault("Content-Type", "application/json")
        if token:
            request_headers["Authorization"] = "Bearer " + token
        if origin is not None:
            request_headers["Origin"] = origin
        connection = http.client.HTTPConnection("127.0.0.1", self.server.server_port, timeout=5)
        try:
            connection.request(method, path, body=raw, headers=request_headers)
            response = connection.getresponse()
            body = response.read()
            content = json.loads(body) if "application/json" in response.getheader("Content-Type", "") else body
            return response.status, content, dict(response.getheaders())
        finally:
            connection.close()

    def ui(self, action, data=None, token=None, origin=None):
        return self.request("POST", self.ui_path + "/" + action, data if data is not None else {},
                            token=token or self.ui_token, origin=origin or self.server.origin)

    def send(self, **overrides):
        data = {"provider": "chatgpt", "message": "What should I do?", "model": "account-model", "shareContext": False}
        data.update(overrides)
        return self.ui("send", data)

    def test_stream_stop_discards_partial_and_cancels_provider(self):
        self.provider.release.clear()
        status, result, _ = self.ui("start", {"provider": "chatgpt", "message": "Hello", "model": "account-model", "shareContext": False})
        self.assertEqual(status, 200)
        self.assertTrue(self.provider.started.wait(2))
        job = result["job"]
        self.assertEqual(self.ui("poll", {"job": job})[1]["text"], "Partial")
        self.assertEqual(self.ui("stop", {"job": job})[0], 200)
        self.provider.release.set()
        self.assertEqual(self.ui("poll", {"job": job})[1]["error"]["code"], "response_cancelled")
        self.assertEqual(self.ui("status")[1]["histories"]["chatgpt"], [])

    def test_stream_completion_commits_only_complete_reply(self):
        status, result, _ = self.ui("start", {"provider": "chatgpt", "message": "Hello", "model": "account-model", "shareContext": False})
        self.assertEqual(status, 200)
        self.assertTrue(self.provider.started.wait(2))
        for _ in range(50):
            progress = self.ui("poll", {"job": result["job"]})[1]
            if progress["done"]:
                break
            threading.Event().wait(0.01)
        self.assertTrue(progress["done"])
        self.assertEqual(progress["text"], "Partial reply")
        self.assertEqual(self.ui("status")[1]["histories"]["chatgpt"][-1]["content"], "Partial reply")

    def test_registry_allowlist_and_unavailable_site(self):
        from game_chat_companion.providers import ProviderManager
        provider = ProviderManager()
        from game_chat_companion.server import validate_configuration
        config = dict(CONFIGURATION, allowedProviders=list(provider.status()))
        self.assertEqual(validate_configuration(config, set(provider.status()))["allowedProviders"], config["allowedProviders"])
        self.assertIsNone(provider.status()["muse"]["site"])
        self.assertEqual(self.request("GET", "/providers")[1]["providers"][0]["id"], "chatgpt")

    def test_provider_removal_cancels_stream_and_discards_output(self):
        self.provider.release.clear()
        _, result, _ = self.ui("start", {"provider": "chatgpt", "message": "Hello", "model": "account-model", "shareContext": False})
        self.assertTrue(self.provider.started.wait(2))
        self.assertEqual(self.request("PUT", self.game_path, dict(CONFIGURATION, allowedProviders=["claude"]), self.update_token)[0], 200)
        self.provider.release.set()
        self.assertEqual(self.ui("poll", {"job": result["job"]})[1]["error"]["code"], "response_cancelled")
        self.assertEqual(self.ui("status")[1]["histories"]["chatgpt"], [])

    def test_remember_requires_allowed_provider_and_boolean(self):
        self.assertEqual(self.ui("remember", {"provider": "chatgpt", "enabled": True})[0], 200)
        self.assertEqual(self.provider.remembered, (True, "chatgpt"))
        self.assertEqual(self.ui("remember", {"provider": "chatgpt", "enabled": "yes"})[0], 400)
        self.assertEqual(self.ui("remember", {"provider": "unknown", "enabled": True})[0], 400)

    def test_context_pairing_requires_explicit_revision_bound_consent(self):
        status, pair, _ = self.request("POST", "/v1/context-pairings", {"provider": "claude"})
        self.assertEqual(status, 201)
        self.assertRegex(pair["code"], r"^\d{8}$")
        path = "/v1/context-pairings/" + pair["pairingId"] + "/snapshot"
        self.assertEqual(self.request("POST", path, {}, pair["token"])[0], 409)
        self.assertEqual(self.request("POST", path, {}, "incorrect")[0], 401)
        self.assertEqual(self.request("POST", path, {}, pair["token"], self.server.origin)[0], 403)
        pending = self.ui("status")[1]["pendingContext"]
        self.assertEqual(pending, [{"pairingId": pair["pairingId"], "provider": "claude", "code": pair["code"]}])
        self.assertNotIn(pair["token"], json.dumps(pending))
        approval = {"pairingId": pair["pairingId"], "contextRevision": 1}
        self.assertEqual(self.ui("approve-context", dict(approval, contextRevision=0))[0], 409)
        self.assertEqual(self.ui("approve-context", approval)[0], 200)
        status, snapshot, _ = self.request("POST", path, {}, pair["token"])
        self.assertEqual(status, 200)
        self.assertEqual(snapshot, {"displayName": CONFIGURATION["displayName"], "guidance": CONFIGURATION["guidance"],
                                    "state": CONFIGURATION["state"], "revision": 1})
        self.assertEqual(self.request("PUT", self.game_path, CONFIGURATION, self.update_token)[0], 200)
        self.assertEqual(self.request("POST", path, {}, pair["token"])[0], 401)

    def test_context_grant_expires_and_rejects_removed_provider(self):
        _, pair, _ = self.request("POST", "/v1/context-pairings", {"provider": "claude"})
        self.assertEqual(self.request("PUT", self.game_path, dict(CONFIGURATION, allowedProviders=["chatgpt"]), self.update_token)[0], 200)
        self.assertEqual(self.ui("approve-context", {"pairingId": pair["pairingId"], "contextRevision": 2})[0], 403)
        self.server.pairings[pair["pairingId"]]["expires"] = 0
        path = "/v1/context-pairings/" + pair["pairingId"] + "/snapshot"
        self.assertEqual(self.request("POST", path, {}, pair["token"])[0], 401)

    def test_context_grant_revokes_on_clear_logout_and_close(self):
        for action in ("clear", "logout", "close"):
            status, pair, _ = self.request("POST", "/v1/context-pairings", {"provider": "claude"})
            self.assertEqual(status, 201)
            self.assertEqual(self.ui("approve-context", {"pairingId": pair["pairingId"], "contextRevision": 1})[0], 200)
            if action == "clear":
                self.ui("clear", {"provider": "claude"})
            elif action == "logout":
                self.ui("logout", {"provider": "chatgpt"})
            else:
                self.request("DELETE", self.game_path, token=self.update_token)
            path = "/v1/context-pairings/" + pair["pairingId"] + "/snapshot"
            self.assertEqual(self.request("POST", path, {}, pair["token"])[0], 401)

    def test_game_capability_cannot_read_ui_or_messages(self):
        self.assertEqual(self.send()[0], 200)
        self.assertEqual(self.ui("status", token=self.update_token)[0], 401)
        self.assertEqual(self.request("GET", self.game_path, token=self.update_token)[0], 405)
        status, result, _ = self.request("PUT", self.game_path, CONFIGURATION, self.update_token)
        self.assertEqual((status, result), (200, {"ok": True}))
        self.assertNotIn(self.provider.reply, json.dumps(result))
        self.assertEqual(self.request("PUT", self.game_path, CONFIGURATION, self.ui_token)[0], 401)

    def test_browser_capability_only_reaches_browser_fragment(self):
        status, result, _ = self.request("POST", self.game_path + "/open", {"provider": "chatgpt"}, self.update_token)
        self.assertEqual((status, result), (200, {"ok": True}))
        opened = urlsplit(self.opened[0])
        fragment = parse_qs(opened.fragment)
        self.assertEqual(opened.query, "")
        self.assertEqual(fragment["token"], [self.ui_token])
        self.assertEqual(fragment["session"], [self.session_id])
        self.assertNotEqual(self.ui_token, self.update_token)
        self.assertEqual(self.request("POST", self.game_path + "/open", {"provider": "chatgpt"}, self.update_token)[0], 429)
        static = self.request("GET", "/")[1]
        self.assertNotIn(self.ui_token.encode(), static)

    def test_host_origin_and_content_type_defeat_browser_cross_origin_requests(self):
        self.assertEqual(self.request("GET", "/health", headers={"Host": "attacker.test"})[0], 403)
        self.assertEqual(self.request("POST", "/v1/game-sessions", CONFIGURATION, origin="https://attacker.test")[0], 403)
        self.assertEqual(self.request("POST", "/v1/game-sessions", CONFIGURATION, origin=self.server.origin)[0], 403)
        self.assertEqual(self.request("POST", self.ui_path + "/status", {}, token=self.ui_token)[0], 403)
        self.assertEqual(self.ui("status", origin="null")[0], 403)
        self.assertEqual(self.request("POST", "/v1/game-sessions", CONFIGURATION, headers={"Content-Type": "text/plain"})[0], 415)
        self.assertEqual(self.request("OPTIONS", self.ui_path + "/status", origin="https://attacker.test")[0], 403)

    def test_schema_rejects_unknown_fields_duplicates_size_and_invalid_unicode(self):
        invalid_configs = [dict(CONFIGURATION, url="https://attacker.test"),
                           dict(CONFIGURATION, allowedProviders=["chatgpt", "chatgpt"]),
                           dict(CONFIGURATION, allowedProviders=["unknown"]),
                           dict(CONFIGURATION, state={"password": {"secret": True}}),
                           dict(CONFIGURATION, state={str(i): "value" for i in range(33)}),
                           dict(CONFIGURATION, protocolVersion=True),
                           dict(CONFIGURATION, displayName="\ud800")]
        for config in invalid_configs:
            with self.subTest(config=config):
                self.assertEqual(self.request("POST", "/v1/game-sessions", config)[0], 400)
        for raw in (b'{"state":{},"state":{}}', b'{"value":NaN}'):
            self.assertEqual(self.request("POST", "/v1/game-sessions", raw=raw,
                                          headers={"Content-Type": "application/json"})[0], 400)
        self.assertEqual(self.request("POST", "/v1/game-sessions", raw=b"x" * (MAX_BODY + 1),
                                      headers={"Content-Type": "application/json"})[0], 413)

    def test_context_is_opt_in_and_requires_the_reviewed_revision(self):
        self.assertEqual(self.send()[0], 200)
        messages, _, instructions = self.provider.calls[-1]
        self.assertEqual(messages, [{"role": "user", "content": "What should I do?"}])
        self.assertEqual(instructions, "")
        self.assertEqual(self.send(shareContext=True, contextRevision=1)[0], 200)
        messages, _, instructions = self.provider.calls[-1]
        self.assertIn("Harbor", messages[-2]["content"])
        self.assertIn(CONFIGURATION["guidance"], instructions)
        self.assertEqual(self.request("PUT", self.game_path, CONFIGURATION, self.update_token)[0], 200)
        for revision in (1, True, None):
            with self.subTest(revision=revision):
                status, result, _ = self.send(shareContext=True, contextRevision=revision)
                self.assertEqual((status, result["error"]["code"]), (409, "context_changed"))
        self.assertEqual(len(self.provider.calls), 2)
        self.assertEqual(self.send(shareContext=True, contextRevision=2)[0], 200)

    def test_provider_removal_prevents_send_and_deletes_its_history(self):
        self.assertEqual(self.send()[0], 200)
        config = dict(CONFIGURATION, allowedProviders=["claude"])
        self.request("PUT", self.game_path, config, self.update_token)
        self.assertEqual(self.send()[0], 403)
        self.assertEqual(self.ui("status")[1]["histories"]["chatgpt"], [])
        self.assertEqual(self.ui("website", {"provider": "claude"})[0], 200)
        self.assertEqual(self.opened, ["https://claude.ai"])
        self.assertEqual(len(self.provider.calls), 1)

    def test_clear_during_reply_discards_reply_and_does_not_restore_history(self):
        self.provider.release.clear()
        with ThreadPoolExecutor(max_workers=1) as executor:
            pending = executor.submit(self.send)
            self.assertTrue(self.provider.started.wait(2))
            self.assertEqual(self.send()[0], 409)
            self.assertEqual(self.ui("clear", {"provider": "chatgpt"})[0], 200)
            self.provider.release.set()
            self.assertEqual(pending.result()[0], 409)
        self.assertEqual(self.ui("status")[1]["histories"]["chatgpt"], [])

    def test_provider_remove_and_readd_during_reply_cannot_restore_history(self):
        self.provider.release.clear()
        with ThreadPoolExecutor(max_workers=1) as executor:
            pending = executor.submit(self.send)
            self.assertTrue(self.provider.started.wait(2))
            self.request("PUT", self.game_path, dict(CONFIGURATION, allowedProviders=["claude"]), self.update_token)
            self.request("PUT", self.game_path, CONFIGURATION, self.update_token)
            self.provider.release.set()
            self.assertEqual(pending.result()[0], 409)
        self.assertEqual(self.ui("status")[1]["histories"]["chatgpt"], [])

    def test_final_history_is_bounded_in_utf8_bytes(self):
        self.provider.reply = "🚀" * (MAX_HISTORY_BYTES // 4)
        status, result, _ = self.send()
        self.assertEqual((status, result["error"]["code"]), (409, "history_full"))
        self.assertEqual(self.ui("status")[1]["histories"]["chatgpt"], [])

    def test_logout_clears_all_sessions_and_invalidates_inflight_reply(self):
        second_id, second = self.server.create_session(copy.deepcopy(CONFIGURATION))
        second.histories["chatgpt"] = [{"role": "user", "content": "Other session secret"}]
        self.provider.release.clear()
        with ThreadPoolExecutor(max_workers=1) as executor:
            pending = executor.submit(self.send)
            self.assertTrue(self.provider.started.wait(2))
            self.assertEqual(self.ui("logout")[0], 200)
            self.provider.release.set()
            self.assertEqual(pending.result()[0], 409)
        self.assertEqual(second.histories["chatgpt"], [])
        self.assertEqual(self.ui("status")[1]["histories"]["chatgpt"], [])

    def test_delete_revokes_both_capabilities(self):
        self.assertEqual(self.request("DELETE", self.game_path, token=self.update_token)[0], 200)
        self.assertEqual(self.ui("status")[0], 401)
        self.assertEqual(self.request("PUT", self.game_path, CONFIGURATION, self.update_token)[0], 401)

    def test_static_security_headers_and_fixed_routes(self):
        status, _, headers = self.request("GET", "/")
        self.assertEqual(status, 200)
        self.assertEqual(headers["Cache-Control"], "no-store")
        self.assertEqual(headers["Referrer-Policy"], "no-referrer")
        self.assertIn("frame-ancestors 'none'", headers["Content-Security-Policy"])
        self.assertNotIn("Access-Control-Allow-Origin", headers)
        self.assertEqual(self.request("GET", "/../server.py")[0], 404)
        self.assertEqual(self.request("GET", "/health")[1], {"protocolVersion": 1, "ready": True})

    def test_callback_is_forwarded_without_exposing_values(self):
        status, content, _ = self.request("GET", "/auth/callback?code=private-code&state=random-state")
        self.assertEqual(status, 200)
        self.assertEqual(self.provider.callback, {"code": "private-code", "state": "random-state"})
        self.assertNotIn(b"private-code", content)
        self.assertEqual(self.request("GET", "/auth/callback?state=one&state=two")[0], 400)


if __name__ == "__main__":
    unittest.main()
