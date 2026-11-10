#!/usr/bin/env python3
"""Run the offline sample app in headless Chromium."""
import json
import os
from pathlib import Path
import socket
import shutil
import subprocess
import tempfile
import time
import unittest
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

from playwright.sync_api import expect, sync_playwright

ROOT = Path(__file__).resolve().parents[2]
def find_dotnet():
    configured = os.environ.get("AIFRONT_DOTNET") or os.environ.get("DOTNET")
    if configured:
        return configured
    installed = shutil.which("dotnet")
    if installed:
        return installed
    editors = Path("/Applications/Unity/Hub/Editor")
    for sdk in sorted(editors.glob("*/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet"), reverse=True):
        if sdk.is_file():
            return str(sdk)
    raise RuntimeError("Install .NET 8 or set AIFRONT_DOTNET to a compatible dotnet executable")


def request(url, method="GET", data=None, headers=None):
    payload = None if data is None else json.dumps(data).encode()
    headers = {**({"Content-Type": "application/json"} if payload is not None else {}), **(headers or {})}
    try:
        with urlopen(Request(url, payload, headers, method=method), timeout=3) as response:
            return response.status, response.read()
    except HTTPError as error:
        return error.code, error.read()


class SampleAppTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory(prefix="aifront-qa-")
        with socket.socket() as sock:
            sock.bind(("127.0.0.1", 0))
            cls.port = sock.getsockname()[1]
        cls.url = f"http://127.0.0.1:{cls.port}"
        cls.log = open(Path(cls.tmp.name) / "server.log", "w+")
        env = {**os.environ, "TMPDIR": "/tmp", "AIFRONT_SETTINGS_PATH": str(Path(cls.tmp.name) / "settings.json")}
        cls.process = subprocess.Popen([find_dotnet(), "run", "--project", "apps/AIFront.TestApp", "--", "--urls", cls.url], cwd=ROOT, env=env, stdout=cls.log, stderr=subprocess.STDOUT)
        deadline = time.monotonic() + 60
        while time.monotonic() < deadline:
            if cls.process.poll() is not None:
                break
            try:
                if request(cls.url + "/api/state")[0] == 200:
                    break
            except (URLError, TimeoutError):
                time.sleep(0.1)
        else:
            raise RuntimeError("Sample app did not become ready")
        if cls.process.poll() is not None:
            cls.log.seek(0)
            raise RuntimeError("Sample app exited:\n" + cls.log.read())
        cls.playwright = sync_playwright().start()
        cls.browser = cls.playwright.chromium.launch(headless=True)

    @classmethod
    def tearDownClass(cls):
        cls.browser.close()
        cls.playwright.stop()
        cls.process.terminate()
        try:
            cls.process.wait(timeout=5)
        except subprocess.TimeoutExpired:
            cls.process.kill()
            cls.process.wait()
        cls.log.close()
        cls.tmp.cleanup()

    def setUp(self):
        self.context = self.browser.new_context()
        self.page = self.context.new_page()
        self.page.goto(self.url)

    def tearDown(self):
        self.context.close()

    def capture(self, name):
        directory = os.environ.get("AIFRONT_SCREENSHOTS")
        if directory:
            Path(directory).mkdir(parents=True, exist_ok=True)
            self.page.screenshot(path=str(Path(directory) / (name + ".png")), full_page=True)

    def test_player_flow(self):
        page = self.page
        get = page.get_by_test_id
        expect(get("mode")).to_have_value("fixture")
        expect(page.locator("#modeBadge")).to_contain_text("OFFLINE FIXTURE")
        get("reset").click()
        expect(get("open")).to_be_visible()
        get("open").click()
        self.capture("providers")
        for provider in ("codex", "antigravity", "copilot", "claude"):
            button = get("provider-" + provider)
            expect(button).to_be_visible()
            self.assertTrue(button.locator(".icon").inner_text())
        get("provider-codex").click()
        expect(page.get_by_role("heading", name="Set up Codex")).to_be_visible()
        self.capture("setup")
        page.get_by_role("button", name="Back", exact=True).click()
        expect(get("provider-codex")).to_be_visible()
        get("provider-codex").click()
        get("path").fill("/nonexistent/aifront-fixture-must-not-launch")
        get("use-provider").click()
        expect(get("draft")).to_be_focused()
        self.assertEqual(page.locator('input[type="file"], input[type="password"]').count(), 0)
        self.assertEqual(page.get_by_label("API key").count(), 0)
        self.assertEqual(page.get_by_text("JSON", exact=False).count(), 1)  # developer tools only
        get("settings").click()
        get("change-provider").click()
        get("provider-codex").click()
        expect(get("path")).to_have_value("/nonexistent/aifront-fixture-must-not-launch")
        page.get_by_role("button", name="Back", exact=True).click()
        page.get_by_role("button", name="Back", exact=True).click()
        page.get_by_role("button", name="Back to chat").click()
        page.get_by_role("button", name="Close", exact=True).click()
        get("open").click()
        expect(get("draft")).to_be_visible()
        self.assertIsNone(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"])

        get("draft").fill("unsent draft")
        page.wait_for_function("async () => (await (await fetch('/api/state')).json()).draft === 'unsent draft'")
        get("context").fill('{"application":"Draft test","status":"ready"}')
        with page.expect_response(lambda response: response.url.endswith("/api/development") and response.request.method == "PUT"):
            get("apply-context").click()
        expect(get("draft")).to_have_value("unsent draft")
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["draft"], "unsent draft")
        get("reset").click()
        expect(get("open")).to_be_visible()
        get("open").click()
        get("provider-codex").click()
        get("use-provider").click()
        expect(get("draft")).to_have_value("")
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["draft"], "")

        get("draft").fill("line one")
        get("draft").press("Shift+Enter")
        get("draft").press_sequentially("line two")
        expect(get("draft")).to_have_value("line one\nline two")
        get("draft").press("Enter")
        expect(get("conversation")).to_contain_text("line one")
        expect(get("conversation")).to_contain_text("Fixture response")
        self.capture("chat")
        page.set_viewport_size({"width": 390, "height": 844})
        self.capture("chat-narrow")
        page.set_viewport_size({"width": 1280, "height": 720})

        get("scenario").select_option("error")
        get("open").click()
        get("provider-codex").click()
        get("use-provider").click()
        get("draft").fill("retry me")
        get("send").click()
        expect(get("retry")).to_be_visible()
        get("retry").click()
        expect(get("conversation")).to_contain_text("Fixture response")
        self.assertEqual(get("conversation").get_by_text("retry me", exact=False).count(), 1)

        get("scenario").select_option("slow")
        get("open").click()
        get("provider-codex").click()
        get("use-provider").click()
        get("context").fill('{"location":"Forest"}')
        get("apply-context").click()
        expect(page.locator("#devStatus")).to_have_text("Developer settings applied.")
        get("draft").fill("first snapshot")
        get("send").click()
        expect(get("waiting")).to_be_visible()
        expect(get("conversation")).to_contain_text("Fixture response:")
        expect(get("send")).to_be_disabled()
        first = json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"]
        self.assertIn("Forest", first["context"]["json"])
        get("context").fill('{"location":"Cave"}')
        get("apply-context").click()
        self.assertIn("Forest", json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"]["context"]["json"])
        get("stop").click()
        expect(get("waiting")).to_have_count(0)
        get("draft").fill("second snapshot")
        get("send").click()
        expect(get("waiting")).to_be_visible()
        second = json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"]
        self.assertIn("Cave", second["context"]["json"])
        get("settings").click()
        page.get_by_role("button", name="Back to chat").click()
        expect(get("conversation")).to_contain_text("second snapshot")
        get("settings").click()
        get("change-provider").click()
        get("provider-copilot").click()
        get("use-provider").click()
        expect(get("conversation")).not_to_contain_text("second snapshot")
        expect(get("waiting")).to_have_count(0)

        dev = json.loads(request(self.url + "/api/development")[1])
        dev.update(scenario="invalidsetup", reset=False)
        valid_headers = {"Origin": self.url, "X-AIFront-Test": "1"}
        self.assertEqual(request(self.url + "/api/development", "PUT", dev, valid_headers)[0], 200)
        page.get_by_role("button", name="Close", exact=True).click()
        get("open").click()
        expect(get("provider-copilot")).to_be_visible()
        get("provider-copilot").click()
        expect(get("path")).to_be_visible()
        get("use-provider").click()
        expect(page.get_by_role("alert")).to_be_visible()

    def test_http_boundary(self):
        valid = {"Origin": self.url, "X-AIFront-Test": "1"}
        self.assertEqual(request(self.url + "/api/command", "POST", {"type": "open"}, {**valid, "Origin": "https://foreign.example"})[0], 403)
        self.assertEqual(request(self.url + "/api/command", "POST", {"type": "open"}, {**valid, "Host": "foreign.example"})[0], 403)
        self.assertEqual(request(self.url + "/api/command", "POST", {"type": "open"})[0], 403)
        self.assertEqual(request(self.url + "/api/command", "POST", {"type": "x" * 70000}, valid)[0], 413)


if __name__ == "__main__":
    unittest.main(verbosity=2)
