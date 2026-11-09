#!/usr/bin/env python3
"""Run an offline browser smoke test against the companion and a fake provider."""
import argparse
import functools
import json
import sys
import threading
import traceback
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.error import HTTPError
from urllib.parse import urlencode, urlsplit
from urllib.request import Request, urlopen

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "companion"))

from playwright.sync_api import Error as PlaywrightError, expect, sync_playwright
from game_chat_companion.providers import ProviderManager
from game_chat_companion.server import CompanionServer
from tests.test_server import CONFIGURATION, FakeProvider


class StubOAuth:
    def status(self):
        return {"authenticated": False, "planEnabled": False, "pending": False}


class BrowserProvider(FakeProvider):
    def __init__(self):
        super().__init__()
        self.registry = ProviderManager(oauth=StubOAuth())
        self.release.clear()

    def status(self):
        status = self.registry.status()
        status.update(super().status())
        return status

    def stream_reply(self, messages, model_id, instructions="", provider_id="chatgpt", cancellation=None):
        self.started.set()
        yield {"type": "delta", "text": "<img src=x onerror=alert(1)>"}
        while not self.release.wait(0.02):
            if cancellation.cancelled:
                return
        if not cancellation.cancelled:
            yield {"type": "delta", "text": " complete"}
            yield {"type": "completed"}


def request(origin, method, path, body=None, token=None):
    headers = {}
    if body is not None:
        body = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"
    if token:
        headers["Authorization"] = "Bearer " + token
    try:
        with urlopen(Request(origin + path, data=body, headers=headers, method=method), timeout=5) as response:
            return response.status, response.read().decode()
    except HTTPError as error:
        return error.code, error.read().decode()


def allow_only_origin(context, origin, errors):
    allowed = urlsplit(origin)

    def route_request(route):
        target = urlsplit(route.request.url)
        if target.scheme == allowed.scheme and target.netloc == allowed.netloc:
            route.continue_()
        else:
            errors.append("Blocked nonlocal browser request: " + target.scheme + "://" + target.netloc)
            route.abort()

    context.route("**/*", route_request)


class WebGLHandler(SimpleHTTPRequestHandler):
    def end_headers(self):
        if self.path.endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
        super().end_headers()

    def guess_type(self, path):
        if path.endswith(".wasm.gz"):
            return "application/wasm"
        if path.endswith(".js.gz"):
            return "application/javascript"
        return super().guess_type(path)

    def log_message(self, format, *args):
        pass


def check_webgl(browser, directory):
    handler = functools.partial(WebGLHandler, directory=str(directory))
    server = ThreadingHTTPServer(("127.0.0.1", 0), handler)
    thread = threading.Thread(target=server.serve_forever, daemon=True)
    thread.start()
    errors = []
    context = browser.new_context(service_workers="block")
    allow_only_origin(context, "http://127.0.0.1:%d" % server.server_port, errors)
    page = context.new_page()
    page.on("pageerror", lambda error: errors.append(str(error)))
    page.on("dialog", lambda dialog: (errors.append(dialog.message), dialog.dismiss()))
    try:
        page.goto("http://127.0.0.1:%d/" % server.server_port, wait_until="domcontentloaded")
        page.locator("#unity-canvas").wait_for()
        page.wait_for_function("document.querySelector('#unity-loading-container').style.display === 'none'", timeout=60000)
        assert not errors, errors
        return {"status": "passed", "detail": "Chromium executed the WebGL player and completed its loader."}
    except Exception as error:
        return {"status": "failed", "detail": str(error), "errors": errors}
    finally:
        context.close()
        server.shutdown()
        server.server_close()
        thread.join(2)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--webgl", type=Path, help="Optional path to a built WebGL player")
    args = parser.parse_args()
    provider = BrowserProvider()
    server = CompanionServer(("127.0.0.1", 0), provider, browser_open=lambda url: True)
    thread = threading.Thread(target=server.serve_forever, kwargs={"poll_interval": 0.01}, daemon=True)
    thread.start()
    config = dict(CONFIGURATION, allowedProviders=list(provider.status()), guidance='<img src=x onerror=alert(1)>')
    result = {"status": "failed", "checks": [], "errors": []}
    try:
        code, body = request(server.origin, "POST", "/v1/game-sessions", config)
        assert code == 201
        game = json.loads(body)
        session = server.sessions[game["sessionId"]]
        game_path = "/v1/game-sessions/" + game["sessionId"]
        browser_url = server.origin + "/#" + urlencode({"session": game["sessionId"], "token": session.ui_token, "provider": "chatgpt"})
        with sync_playwright() as playwright:
            browser = playwright.chromium.launch(headless=True)
            context = browser.new_context(service_workers="block")
            allow_only_origin(context, server.origin, result["errors"])
            page = context.new_page()
            try:
                page.goto("https://offline-test.invalid/", timeout=3000)
                raise AssertionError("Nonlocal navigation was allowed")
            except PlaywrightError:
                assert result["errors"].pop() == "Blocked nonlocal browser request: https://offline-test.invalid"
            result["checks"].append("browser blocks external network")
            page.close()
            page = context.new_page()
            page.on("pageerror", lambda error: result["errors"].append(str(error)))
            page.on("console", lambda message: result["errors"].append(message.text) if message.type == "error" else None)
            page.on("dialog", lambda dialog: (result["errors"].append("Unexpected dialog"), dialog.dismiss()))
            page.goto(browser_url, wait_until="networkidle")
            page.locator("#model").select_option("account-model")
            page.locator("#share-context").check()
            config["state"] = {"location": "Changed"}
            assert request(server.origin, "PUT", game_path, config, game["updateToken"])[0] == 200
            expect(page.locator("#share-context")).not_to_be_checked(timeout=8000)
            result["checks"].append("snapshot change revokes context consent")
            assert page.locator("#guidance").text_content() == config["guidance"]
            assert page.locator("#guidance img").count() == 0
            page.locator("#message").fill("First question")
            page.locator("#send").click()
            page.locator("#messages").get_by_text("<img src=x onerror=alert(1)>", exact=False).wait_for()
            assert page.locator("#messages img").count() == 0
            page.locator("#stop").click()
            page.locator("#stop").wait_for(state="hidden")
            page.wait_for_timeout(300)
            assert "<img" not in page.locator("#messages").inner_text()
            result["checks"].append("progressive text is inert and stop discards it")
            page.locator("#message").fill("Second question")
            page.locator("#send").click()
            page.locator("#messages").get_by_text("<img src=x onerror=alert(1)>", exact=False).wait_for()
            provider.release.set()
            page.get_by_text("Reply received. It was not shared with the game.").wait_for()
            assert "complete" in page.locator("#messages").inner_text()
            result["checks"].append("model selection and streamed completion")
            page.locator("#clear").click()
            page.get_by_text("Local conversation cleared. Context sharing is off.").wait_for()
            assert "Second question" not in page.locator("#messages").inner_text()
            page.locator("#share-context").check()
            page.locator("#provider").select_option("muse")
            assert not page.locator("#share-context").is_checked()
            assert page.locator("#website").is_hidden()
            assert "Muse" in page.locator("#provider").inner_text()
            page.locator("#provider").select_option("chatgpt")
            assert not page.locator("#share-context").is_checked()
            result["checks"].append("clear, provider labels, Muse fallback, and provider consent reset")
            status, body = request(server.origin, "POST", "/v1/context-pairings", {"provider": "claude"})
            assert status == 201
            pairing = json.loads(body)
            snapshot_path = "/v1/context-pairings/" + pairing["pairingId"] + "/snapshot"
            assert request(server.origin, "POST", snapshot_path, {}, pairing["token"])[0] == 409
            page.locator("#context-pairing").wait_for(state="visible", timeout=8000)
            assert pairing["code"] in page.locator("#pairing").inner_text()
            assert config["guidance"] in page.locator("#pairing-preview").inner_text()
            page.locator("#pairing-consent").check()
            page.locator("#approve-context").click()
            page.get_by_text("Local context access approved for this request. It expires shortly.").wait_for()
            status, body = request(server.origin, "POST", snapshot_path, {}, pairing["token"])
            assert status == 200 and json.loads(body)["state"] == config["state"]
            result["checks"].append("explicit code-matched read-only context grant")
            page.locator("#logout").click()
            page.get_by_text("Signed out.").wait_for()
            assert not provider.authenticated
            assert request(server.origin, "POST", snapshot_path, {}, pairing["token"])[0] == 401
            result["checks"].append("logout")
            code, public = request(server.origin, "GET", "/providers")
            assert code == 200 and session.ui_token not in public and game["updateToken"] not in public
            code, public = request(server.origin, "GET", game_path, token=game["updateToken"])
            assert code == 405 and "Second question" not in public and session.ui_token not in public
            result["checks"].append("public registry and game API do not expose credentials or chat")
            assert not result["errors"], result["errors"]
            if args.webgl:
                result["webgl"] = check_webgl(browser, args.webgl.resolve())
            browser.close()
        result["status"] = "passed" if result.get("webgl", {}).get("status", "passed") == "passed" else "failed"
    except Exception as error:
        result["errors"].append(traceback.format_exc())
    finally:
        provider.release.set()
        server.shutdown()
        server.server_close()
        thread.join(2)
        output = ROOT / ".local/test-results/browser.json"
        output.parent.mkdir(parents=True, exist_ok=True)
        output.write_text(json.dumps(result, indent=2) + "\n")
        print(json.dumps(result, indent=2))
    return 0 if result["status"] == "passed" else 1


if __name__ == "__main__":
    sys.exit(main())
