#!/usr/bin/env python3
"""Run the offline sample app in headless Chromium."""
import json
import os
from pathlib import Path
import socket
import shutil
import shlex
import subprocess
import sys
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


def copy_cli_fixture(source, destination, name):
    destination.mkdir(parents=True, exist_ok=True)
    executable = "AIFront.CliFixture.exe" if os.name == "nt" else "AIFront.CliFixture"
    client = destination / name
    for file in source.iterdir():
        if file.is_file():
            shutil.copy2(file, client if file.name == executable else destination / file.name)
    if os.name != "nt":
        assembly = destination / "AIFront.CliFixture.dll"
        client.write_text(f'#!/bin/sh\nexec {shlex.quote(find_dotnet())} {shlex.quote(str(assembly))} "$@"\n')
        client.chmod(0o700)
    return client


class SampleAppTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory(prefix="aifront-qa-")
        with socket.socket() as sock:
            sock.bind(("127.0.0.1", 0))
            cls.port = sock.getsockname()[1]
        cls.url = f"http://127.0.0.1:{cls.port}"
        cls.log = open(Path(cls.tmp.name) / "server.log", "w+")
        cls.settings_path = Path(cls.tmp.name) / "settings.json"
        env = {**os.environ, "AIFRONT_SETTINGS_PATH": str(cls.settings_path)}
        dotnet = find_dotnet()
        if os.name != "nt":
            env["TMPDIR"] = "/tmp"
        cls.cli_fixture = Path(cls.tmp.name) / "fixture-build"
        subprocess.run([dotnet, "build", "tests/AIFront.CliFixture", "--output", str(cls.cli_fixture)],
                       cwd=ROOT, env=env, stdout=cls.log, stderr=subprocess.STDOUT, check=True)
        cls.process = subprocess.Popen([dotnet, "run", "--project", "apps/AIFront.TestApp", "--", "--urls", cls.url], cwd=ROOT, env=env, stdout=cls.log, stderr=subprocess.STDOUT)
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

    def configure(self, **changes):
        settings = json.loads(request(self.url + "/api/development")[1])
        settings.update(changes)
        status, body = request(self.url + "/api/development", "PUT", settings,
                               {"Origin": self.url, "X-AIFront-Test": "1"})
        self.assertEqual(status, 200, body)

    def setUp(self):
        self.settings_path.unlink(missing_ok=True)
        self.configure(mode="fixture", scenario="success", reset=True,
                       context='{"application":"AI-front test app","status":"ready"}', guidance="")
        self.context = self.browser.new_context()
        self.page = self.context.new_page()
        self.page.goto(self.url)
        expect(self.page.locator("#modeBadge")).to_contain_text("OFFLINE DEMO")
        self.page.locator("#developerTools > summary").click()

    def tearDown(self):
        self.context.close()

    def capture(self, name):
        directory = os.environ.get("AIFRONT_SCREENSHOTS")
        if directory:
            Path(directory).mkdir(parents=True, exist_ok=True)
            tools = self.page.locator("#developerTools")
            was_open = tools.evaluate("element => element.open")
            tools.evaluate("element => element.open = false")
            try:
                self.page.screenshot(path=str(Path(directory) / (name + ".png")), full_page=True)
            finally:
                tools.evaluate("(element, opened) => element.open = opened", was_open)

    def enter_chat(self, provider="codex"):
        get = self.page.get_by_test_id
        get("open").click()
        get("provider-" + provider).click()
        get("use-provider").click()
        expect(get("draft")).to_be_focused()

    def sign_in(self, control):
        with self.page.expect_response(lambda response: response.url.endswith("/api/account/start")) as result:
            control.press("Enter")
        self.assertTrue(result.value.ok)
        self.assertEqual(result.value.json(), {"started": True})
        self.assertEqual(len(self.context.pages), 1)

    def wait_for_answer(self):
        self.page.wait_for_function("""async () => {
            const state = await (await fetch('/api/state')).json();
            return !state.isWaiting && state.messages.some(message => message.role === 'assistant');
        }""", timeout=10000)
        expect(self.page.get_by_test_id("waiting")).to_have_count(0)

    def assert_fits_viewport(self):
        self.assertTrue(self.page.evaluate(
            "document.documentElement.scrollWidth <= window.innerWidth"),
            "The page must not require horizontal scrolling")
        boxes = self.page.locator("#app button, #app input, #app textarea, #app select").evaluate_all("""elements => elements
            .filter(element => getComputedStyle(element).visibility !== 'hidden')
            .map(element => element.getBoundingClientRect().toJSON())
            .filter(box => box.width > 0 && box.height > 0)""")
        for box in boxes:
            self.assertGreaterEqual(box["x"], 0)
            self.assertLessEqual(box["x"] + box["width"], self.page.viewport_size["width"] + 1)

    def test_player_flow(self):
        page = self.page
        get = page.get_by_test_id
        expect(get("mode")).to_have_value("fixture")
        expect(page.locator("#modeBadge")).to_contain_text("OFFLINE DEMO")
        get("reset").click()
        expect(get("open")).to_be_visible()
        get("open").click()
        self.capture("providers")
        for provider in ("codex", "antigravity", "copilot", "claude"):
            button = get("provider-" + provider)
            expect(button).to_be_visible()
            self.assertTrue(button.locator(".icon").inner_text())
        get("provider-codex").click()
        expect(page.get_by_role("heading", name="Try Codex")).to_be_visible()
        self.capture("setup")
        page.get_by_role("button", name="Back", exact=True).click()
        expect(get("provider-codex")).to_be_visible()
        get("provider-codex").click()
        expect(get("path")).to_have_count(0)
        get("use-provider").click()
        expect(get("draft")).to_be_focused()
        self.assertEqual(page.locator('input[type="file"], input[type="password"]').count(), 0)
        self.assertEqual(page.get_by_label("API key").count(), 0)
        self.assertEqual(page.locator("#app").get_by_text("JSON", exact=False).count(), 0)
        get("settings").click()
        get("change-provider").click()
        get("provider-codex").click()
        expect(get("draft")).to_be_focused()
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
        self.assert_fits_viewport()
        self.capture("chat-narrow")
        page.set_viewport_size({"width": 1280, "height": 720})

        get("scenario").select_option("error")
        get("open").click()
        get("provider-codex").click()
        get("use-provider").click()
        get("draft").fill("retry me")
        get("send").click()
        expect(get("retry")).to_be_visible()
        failure = json.loads(request(self.url + "/api/state")[1])["error"]
        get("draft").fill("draft after failure")
        get("settings").click()
        page.get_by_role("button", name="Back to chat", exact=True).click()
        expect(page.get_by_role("alert").filter(has_text=failure)).to_be_visible()
        expect(get("draft")).to_have_value("draft after failure")
        get("context").fill('{"location":"Retry context"}')
        get("apply-context").click()
        get("retry").click()
        expect(get("conversation")).to_contain_text("Fixture response")
        self.assertIn("Retry context", json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"]["context"]["json"])
        self.assertEqual(get("conversation").get_by_text("retry me", exact=False).count(), 1)
        expect(get("draft")).to_have_value("draft after failure")

        get("scenario").select_option("slow")
        get("open").click()
        get("provider-codex").click()
        get("use-provider").click()
        get("context").fill('{"location":"Forest"}')
        get("apply-context").click()
        expect(page.locator("#devStatus")).to_contain_text("saved for the next message")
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
        get("use-provider").click()
        expect(page.get_by_role("alert")).to_be_visible()

    def test_real_setup_guidance_and_manual_path_recovery(self):
        page = self.page
        get = page.get_by_test_id
        self.context.grant_permissions(["clipboard-read", "clipboard-write"])
        get("mode").select_option("installed")
        expect(page.locator("#modeBadge")).to_contain_text("YOUR ACCOUNTS")
        expect(get("scenario")).to_be_disabled()
        page.locator("#developerTools > summary").click()
        expect(get("mode")).to_be_hidden()
        get("open").click()
        platform = "Windows PowerShell" if os.name == "nt" else "macOS Terminal" if os.uname().sysname == "Darwin" else "Linux terminal"
        login_arguments = {"codex": ["login"], "antigravity": [],
                           "copilot": ["login", "--web-flow"], "claude": ["auth", "login"]}
        for provider, arguments in login_arguments.items():
            with self.subTest(provider=provider):
                get("provider-" + provider).click()
                self.capture("setup-" + provider)
                page.set_viewport_size({"width": 320, "height": 740})
                self.assert_fits_viewport()
                self.capture("setup-" + provider + "-narrow")
                page.set_viewport_size({"width": 1280, "height": 720})
                guide = get("installation-guide")
                if not guide.evaluate("element => element.open"):
                    guide.locator("summary").first.click()
                expect(get("setup-steps")).to_be_visible()
                expect(get("setup-steps").locator("li")).to_have_count(4)
                expect(guide).to_contain_text("PowerShell" if os.name == "nt" else "Command + Space" if os.uname().sysname == "Darwin" else "application menu")
                expect(guide).to_contain_text("Wait for installation to finish")
                install = get("setup-steps").locator("code").first.inner_text()
                get("setup-steps").get_by_role("button", name="Copy command").first.click()
                expect(page.locator("#copyStatus")).to_contain_text("Command copied")
                self.assertEqual(page.evaluate("navigator.clipboard.readText()"), install)
                expect(page.locator("#app")).to_contain_text(platform)
                expect(get("path")).not_to_have_value("")
                detected_path = get("path").input_value()
                current = json.loads(request(self.url + "/api/state")[1])
                self.assertEqual(detected_path, current["candidatePathDisplay"])
                home = str(Path.home())
                if current["candidatePath"].startswith(home + os.sep):
                    self.assertTrue(detected_path.startswith("~" + os.sep))
                    self.assertNotIn(home, detected_path)
                status = current["candidatePathStatus"]
                self.assertEqual(current["candidate"]["setup"]["steps"][1]["executableArguments"], arguments)
                def quote(value):
                    return "'" + value.replace("'", "''" if os.name == "nt" else "'\\''") + "'"
                if detected_path.startswith(("~/", "~\\")):
                    executable = ("($HOME + " + quote(detected_path[1:]) + ")") if os.name == "nt" else '"$HOME"' + quote(detected_path[1:])
                else:
                    executable = quote(detected_path)
                expected_login = ("& " if os.name == "nt" else "") + " ".join([executable, *map(quote, arguments)])
                if status in ("Expected", "Unavailable"):
                    expected_login = current["candidate"]["setup"]["steps"][1]["command"]
                expect(get("setup-steps").locator("code").nth(1)).to_have_text(expected_login)
                self.assertIn(status, ("Found", "Expected"))
                expect(get("path-status")).to_contain_text("Found" if status == "Found" else "not found yet")
                if status == "Found":
                    self.assertTrue(os.access(current["candidatePath"], os.X_OK))
                locate = get("find-path-step")
                expect(locate).to_contain_text("optional")
                expect(locate).to_contain_text("one file location")
                expect(locate).to_contain_text("If it prints nothing")
                lookup = locate.locator("code").inner_text()
                self.assertEqual(lookup, current["candidate"]["setup"]["findPathCommand"])
                self.assertIn("Get-Command" if os.name == "nt" else "command -v", lookup)
                locate.get_by_role("button", name="Copy command").click()
                self.assertEqual(page.evaluate("navigator.clipboard.readText()"), lookup)
                page.locator("details.official-links > summary").click()
                links = page.locator("details.official-links a")
                self.assertGreaterEqual(links.count(), 2)
                for link in links.all():
                    self.assertTrue(link.get_attribute("href").startswith("https://"))
                self.capture("setup-" + provider + "-instructions")
                page.set_viewport_size({"width": 320, "height": 740})
                self.assert_fits_viewport()
                self.capture("setup-" + provider + "-instructions-narrow")
                page.set_viewport_size({"width": 1280, "height": 720})
                if provider == "codex":
                    quoted_path = "C:\\Users\\Owner's AI client\\codex.exe" if os.name == "nt" else "/tmp/Owner's AI client"
                    expected_copy = "& 'C:\\Users\\Owner''s AI client\\codex.exe' 'login'" if os.name == "nt" else "'/tmp/Owner'\\''s AI client' 'login'"
                    get("path").fill(quoted_path)
                    expect(get("setup-steps").locator("code").nth(1)).to_have_text(expected_copy)
                    get("setup-steps").get_by_role("button", name="Copy command").nth(1).click()
                    self.assertEqual(page.evaluate("navigator.clipboard.readText()"), expected_copy)
                    home_path = "~\\Owner's AI client\\codex.exe" if os.name == "nt" else "~/Owner's AI client"
                    get("path").fill(home_path)
                    get("setup-steps").get_by_role("button", name="Copy command").nth(1).click()
                    home_command = page.evaluate("navigator.clipboard.readText()")
                    expected_home = (
                        "& ($HOME + '\\Owner''s AI client\\codex.exe') 'login'"
                        if os.name == "nt"
                        else "\"$HOME\"'/Owner'\\''s AI client' 'login'"
                    )
                    self.assertEqual(home_command, expected_home)
                    with tempfile.TemporaryDirectory(prefix="aifront-qa-", dir=Path.home()) as directory:
                        mock_client = copy_cli_fixture(self.cli_fixture, Path(directory), "Owner's AI client.exe" if os.name == "nt" else "Owner's AI client")
                        get("path").fill("~/" + mock_client.relative_to(Path.home()).as_posix())
                        get("setup-steps").get_by_role("button", name="Copy command").nth(1).click()
                        copied_command = page.evaluate("navigator.clipboard.readText()")
                        shell = ["powershell.exe", "-NoProfile", "-NonInteractive", "-Command"] if os.name == "nt" else ["/bin/sh", "-c"]
                        copied = subprocess.run([*shell, copied_command], capture_output=True, text=True, check=True)
                        self.assertEqual(copied.stdout, "login\n")
                missing_path = str(Path(self.tmp.name) / "missing AI front client")
                get("path").fill(missing_path)
                get("use-provider").click()
                expect(page.get_by_role("alert").filter(has_text="No client was found")).to_be_visible()
                expect(get("path")).to_have_value(missing_path)
                page.get_by_role("button", name="Back", exact=True).click()
                get("provider-" + provider).click()
                expect(get("path")).to_have_value(missing_path)
                get("find-installation").click()
                expect(get("path")).to_have_value(detected_path)
                expect(get("path-status")).to_contain_text("Found" if status == "Found" else "not found yet")
                page.get_by_role("button", name="Back", exact=True).click()
        self.assertIsNone(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"])
        page.locator("#developerTools").evaluate("element => element.open = true")
        get("mode").select_option("fixture")
        expect(get("open")).to_be_visible()
        expect(page.locator("#modeBadge")).to_contain_text("OFFLINE DEMO")
        expect(get("scenario")).to_be_enabled()
        get("open").click()
        get("provider-codex").click()
        expect(get("path")).to_have_count(0)
        expect(page.locator("#app")).to_contain_text("skip installation and sign-in")
        get("use-provider").click()
        expect(get("draft")).to_be_visible()

    def test_saved_installed_setup_auth_recovery_and_invalidation(self):
        page = self.page
        get = page.get_by_test_id
        fixture_tmp = tempfile.TemporaryDirectory(prefix="aifront-qa-", dir=Path.home())
        self.addCleanup(fixture_tmp.cleanup)
        fixture_directory = Path(fixture_tmp.name)
        client = copy_cli_fixture(self.cli_fixture, fixture_directory, "offline client.exe" if os.name == "nt" else "offline client")
        def write_client(logged_in, delay=False):
            (fixture_directory / "fixture.json").write_text(json.dumps({
                "LoginStatus": "Logged in using ChatGPT" if logged_in else "Not logged in",
                "LoginExitCode": 0 if logged_in else 1,
                "DelayMilliseconds": 2000 if delay else 0,
            }))
        write_client(False, delay=True)
        get("mode").select_option("installed")
        get("open").click()
        get("provider-codex").click()
        get("path").fill(str(client))
        with page.expect_response(lambda response: response.url.endswith("/api/command") and response.request.post_data_json.get("type") == "confirm"):
            get("use-provider").click()
            expect(get("use-provider")).to_be_disabled()
            page.get_by_role("button", name="Back", exact=True).click()
        expect(get("provider-codex")).to_be_visible()
        write_client(False)
        get("provider-codex").click()
        expect(get("path")).to_have_value(str(client))
        get("path").press("Enter")
        expect(page.get_by_role("alert").filter(has_text="Sign in with your account")).to_be_visible()
        expect(get("path")).to_have_value(str(client))
        write_client(True)
        get("use-provider").click()
        expect(get("draft")).to_be_focused()
        self.assertEqual(get("conversation").locator(".message").count(), 0)
        saved = json.loads(self.settings_path.read_text())
        self.assertEqual(saved, {"ProviderId": "codex", "Path": str(client)})
        page.get_by_role("button", name="Close", exact=True).click()
        get("open").click()
        expect(get("draft")).to_be_visible()
        get("settings").click()
        get("manage-provider").click()
        expect(get("path")).to_have_value(str(client))
        expect(get("path-status")).to_contain_text("Saved")
        setup = json.loads(request(self.url + "/api/state")[1])
        self.assertEqual(setup["candidatePath"], str(client))
        display_path = setup["candidatePathDisplay"]
        self.assertTrue(display_path.startswith("~"))
        get("path").fill(display_path)
        expect(get("path-status")).to_contain_text("Saved")
        get("path").fill(str(client))
        expect(get("path-status")).to_contain_text("Saved")
        page.get_by_role("button", name="Back", exact=True).click()
        page.get_by_role("button", name="Back to chat", exact=True).click()
        page.get_by_role("button", name="Close", exact=True).click()
        client.unlink()
        get("open").click()
        expect(get("provider-codex")).to_be_visible()
        expect(page.get_by_role("alert")).to_contain_text("No client was found")
        get("provider-codex").click()
        expect(get("path")).to_have_value(str(client))
        expect(get("path-status")).to_contain_text("Saved")
        get("use-provider").click()
        expect(page.get_by_role("alert")).to_contain_text("No client was found")

    def test_rejected_message_keeps_draft(self):
        get = self.page.get_by_test_id
        self.enter_chat()
        text = "a" * 16385
        get("draft").fill(text)
        get("send").click()
        expect(self.page.locator("#connectionStatus")).to_contain_text("draft is kept")
        expect(get("draft")).to_have_value(text)
        self.assertEqual(get("conversation").locator(".user").count(), 0)
        self.assertIsNone(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"])
        get("draft").fill("shortened message")
        get("send").click()
        expect(get("conversation")).to_contain_text("Fixture response")

    def test_composition_focus_and_navigation(self):
        page = self.page
        get = page.get_by_test_id
        self.enter_chat()
        expect(get("send")).to_be_disabled()
        get("draft").fill("   ")
        expect(get("send")).to_be_disabled()
        page.evaluate("""() => {
            window.composingInput = document.querySelector('#draft');
            composingInput.dispatchEvent(new CompositionEvent('compositionstart', {bubbles: true}));
            composingInput.value = '日本語';
            composingInput.dispatchEvent(new InputEvent('input', {bubbles: true, data: '日本語', isComposing: true}));
        }""")
        page.wait_for_timeout(900)
        self.assertTrue(page.evaluate("composingInput.isConnected"), "Polling must not replace an active IME input")
        expect(get("draft")).to_be_focused()
        page.evaluate("""() => {
            composingInput.dispatchEvent(new KeyboardEvent('keydown', {key: 'Enter', keyCode: 229, bubbles: true}));
        }""")
        self.assertIsNone(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"])
        page.evaluate("""() => {
            composingInput.dispatchEvent(new CompositionEvent('compositionend', {bubbles: true, data: '日本語'}));
        }""")
        get("draft").press("Enter")
        expect(get("conversation")).to_contain_text("Fixture response")
        self.assertEqual(get("conversation").locator(".user").count(), 1)
        get("draft").fill("keep this draft")
        get("settings").click()
        get("change-provider").click()
        get("provider-claude").click()
        page.get_by_role("button", name="Back", exact=True).click()
        page.get_by_role("button", name="Back", exact=True).click()
        page.get_by_role("button", name="Back to chat", exact=True).click()
        expect(get("draft")).to_have_value("keep this draft")
        expect(get("draft")).to_be_focused()
        expect(get("conversation")).to_contain_text("日本語")
        get("settings").click()
        page.get_by_role("button", name="Back to chat", exact=True).click()
        expect(get("draft")).to_have_value("keep this draft")
        page.get_by_role("button", name="Close", exact=True).click()
        get("open").click()
        expect(get("draft")).to_have_value("keep this draft")
        self.assertEqual(get("conversation").locator(".user").count(), 1)

    def test_local_connection_recovery_preserves_draft(self):
        page = self.page
        get = page.get_by_test_id
        self.enter_chat()
        failed = False

        def fail_first_send(route):
            nonlocal failed
            if route.request.post_data_json.get("type") == "send" and not failed:
                failed = True
                route.abort("failed")
            else:
                route.continue_()

        page.route("**/api/command", fail_first_send)
        get("draft").fill("keep on connection failure")
        get("send").click()
        expect(page.locator("#connectionStatus")).to_contain_text("Try the action again")
        expect(get("draft")).to_have_value("keep on connection failure")
        self.assertIsNone(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"])
        get("send").click()
        expect(get("conversation")).to_contain_text("Fixture response")
        expect(page.locator("#connectionStatus")).to_be_hidden()
        self.assertEqual(get("conversation").locator(".user").count(), 1)

    def test_development_controls_stay_outside_product(self):
        page = self.page
        get = page.get_by_test_id
        device = page.get_by_role("region", name="AI-front", exact=True)
        self.assertEqual(device.locator("#mode, #scenario, #renderer, #context, #guidance, #apply, #reset").count(), 0)
        expect(page.get_by_label("Provider mode", exact=True)).to_be_visible()
        self.assertNotIn("Try the flow or use your account", page.locator("body").inner_text())
        self.enter_chat()
        for width in (1280, 320):
            page.set_viewport_size({"width": width, "height": 844})
            page.locator("#developerTools").evaluate("element => element.open = false")
            for name in ("mode", "scenario", "renderer", "context", "guidance", "apply-context", "reset"):
                expect(get(name)).not_to_be_visible()
            expect(get("draft")).to_be_visible()
            expect(get("settings")).to_be_visible()
            expect(page.locator("#modeBadge")).to_contain_text("OFFLINE DEMO")
            self.assert_fits_viewport()
        self.capture("product-pane-narrow")

    def test_formatted_content_and_plain_frontend(self):
        page = self.page
        get = page.get_by_test_id
        get("scenario").select_option("rich")
        self.enter_chat()
        get("draft").fill("What app am I using?")
        get("send").click()
        self.wait_for_answer()
        answer = get("conversation").locator(".assistant")
        expect(answer.get_by_role("heading", name="Context available")).to_be_visible()
        expect(answer.locator("strong").filter(has_text="AI-front test app")).to_be_visible()
        expect(answer.locator("ol > li")).to_have_count(2)
        expect(answer.locator("ul > li")).to_have_count(2)
        expect(answer.locator("pre code").first).to_contain_text('"application": "AI-front test app"')
        expect(answer.get_by_role("link", name="product guide")).to_have_attribute("href", "https://example.com/guide")
        expect(answer.locator("code").filter(has_text="a < b")).to_have_text("a < b")
        expect(answer.locator("pre code").last).to_have_text("E = mc^2")
        self.assertNotIn("$$", answer.inner_text())
        self.assertNotIn("\\(", answer.inner_text())
        state_before = json.loads(request(self.url + "/api/state")[1])
        self.capture("rich-chat")
        page.set_viewport_size({"width": 320, "height": 844})
        self.assert_fits_viewport()
        self.capture("rich-chat-narrow")
        get("renderer").select_option("plain")
        expect(answer.locator(".plain-content")).to_be_visible()
        expect(answer.locator("h2, pre, a, ol, ul")).to_have_count(0)
        plain = answer.locator(".plain-content").inner_text()
        self.assertIn("AI-front test app", plain)
        self.assertIn("https://example.com/guide", plain)
        self.assertIn('"status": "ready"', plain)
        self.assertNotIn("**", plain)
        self.assertIn("a < b", plain)
        self.assertIn("E = mc^2", plain)
        self.assertNotIn("$$", plain)
        self.assertEqual(json.loads(request(self.url + "/api/state")[1]), state_before)
        self.assert_fits_viewport()
        self.capture("plain-chat-narrow")
        get("renderer").select_option("rich")
        expect(answer.locator("pre code").first).to_be_visible()

    def test_response_envelope_and_json_data(self):
        get = self.page.get_by_test_id
        for scenario, question in (("jsonwrapper", "What app am I using?"), ("jsondata", "Show the application data as JSON."), ("jsonwrapper", "Return the response object as JSON.")):
            with self.subTest(scenario=scenario):
                with self.page.expect_response(lambda response: response.url.endswith("/api/development") and response.request.method == "PUT"):
                    get("scenario").select_option(scenario)
                self.enter_chat("copilot")
                get("draft").fill(question)
                with self.page.expect_response(lambda response: response.url.endswith("/api/command") and response.request.post_data_json.get("type") == "send"):
                    get("send").click()
                self.wait_for_answer()
                answer = get("conversation").locator(".assistant")
                if scenario == "jsonwrapper" and "JSON" not in question:
                    expect(answer).to_contain_text("You’re using the AI-front test app.")
                    self.assertNotIn('"response"', answer.inner_text())
                else:
                    completed = json.loads(request(self.url + "/api/state")[1])
                    assistant = next(message for message in reversed(completed["messages"]) if message["role"] == "assistant")
                    rendered = answer.locator(".plain-content")
                    expect(rendered).to_have_text(assistant["plainText"])
                    content = rendered.inner_text()
                    expected = {"response": "You’re using the AI-front test app."} if scenario == "jsonwrapper" else {"application": "AI-front test app", "status": "ready", "response": "data field"}
                    self.assertEqual(json.loads(content), expected)
                self.assertEqual(get("conversation").locator(".user").count(), 1)

    def test_untrusted_content_is_inert(self):
        page = self.page
        get = page.get_by_test_id
        remote_requests = []
        page.on("request", lambda item: remote_requests.append(item.url) if "tracking.example" in item.url else None)
        get("scenario").select_option("unsafe")
        self.enter_chat()
        get("draft").fill("Show the example")
        get("send").click()
        self.wait_for_answer()
        answer = get("conversation").locator(".assistant")
        expect(answer).to_contain_text("Safe answer")
        expect(answer).to_contain_text("Remote image")
        expect(answer.locator("script, img, iframe, object, style")).to_have_count(0)
        links = answer.locator("a")
        expect(links).to_have_count(2)
        expected_links = ["https://example.com/guide", "https://example.com/autolink"]
        self.assertEqual(links.evaluate_all("links => links.map(link => link.getAttribute('href'))"), expected_links)
        completed = json.loads(request(self.url + "/api/state")[1])
        projected = next(message["html"] for message in completed["messages"] if message["role"] == "assistant")
        projected_links = page.evaluate("html => [...new DOMParser().parseFromString(html, 'text/html').querySelectorAll('a')].map(link => link.getAttribute('href'))", projected)
        self.assertEqual(projected_links, expected_links)
        self.assertFalse(page.evaluate("Boolean(window.providerExecuted)"))
        self.assertEqual(remote_requests, [])

    def choose_model(self):
        get = self.page.get_by_test_id
        expect(get("model")).to_be_visible()
        state = json.loads(request(self.url + "/api/state")[1])
        model_id = state["models"][-1]["id"]
        get("model").select_option(model_id)
        self.page.get_by_role("button", name="Open chat", exact=True).press("Enter")
        expect(get("draft")).to_be_focused()
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["activeModelId"], model_id)
        return model_id

    def test_poe_saved_connection_models_and_chat(self):
        page = self.page
        get = page.get_by_test_id
        get("open").click()
        get("provider-poe").press("Enter")
        self.sign_in(get("account-sign-in"))
        expect(get("model")).to_be_visible()
        page.get_by_role("button", name="Back", exact=True).click()
        get("provider-poe").click()
        page.get_by_role("button", name="Open chat as Demo account 1").press("Enter")
        expect(get("model")).to_be_visible()
        expect(page.get_by_role("button", name="Open chat", exact=True)).to_be_disabled()
        expect(page.locator("#app")).to_contain_text("does not verify model access or pricing")
        get("model").select_option("offline-unknown-price")
        expect(get("model-details")).to_contain_text("Price unavailable")
        for width in (1280, 390, 320):
            page.set_viewport_size({"width": width, "height": 900})
            self.assert_fits_viewport()
            self.capture(f"poe-models-{width}")
        model_id = self.choose_model()
        page.get_by_role("button", name="Close", exact=True).click()
        get("open").click()
        expect(get("draft")).to_be_focused()
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["activeModelId"], model_id)
        self.configure(scenario="rich", reset=False)
        get("draft").fill("Synthetic Poe context request")
        get("send").press("Enter")
        self.wait_for_answer()
        answer = get("conversation").locator(".assistant")
        expect(answer.get_by_role("heading", name="Context available")).to_be_visible()
        sent = json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"]
        self.assertIn("AI-front test app", sent["context"]["json"])
        self.capture("poe-chat-320")
        self.assert_fits_viewport()
        get("renderer").select_option("plain")
        expect(answer.locator(".plain-content")).to_contain_text("AI-front test app")
        self.assertEqual(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"], sent)
        page.set_viewport_size({"width": 1280, "height": 900})
        self.capture("poe-chat-desktop")
        self.configure(scenario="slow", reset=False)
        get("draft").fill("Synthetic cancelled turn")
        get("send").click()
        expect(get("waiting")).to_be_visible()
        get("stop").press("Enter")
        expect(get("waiting")).to_have_count(0)
        self.configure(scenario="error", reset=False)
        get("draft").fill("Synthetic retry turn")
        get("send").click()
        expect(get("retry")).to_be_visible()
        expect(page.get_by_role("alert")).to_contain_text("Provider request failed")
        with page.expect_response(lambda response: response.url.endswith("/api/command") and response.request.post_data_json.get("type") == "retry"):
            get("retry").press("Enter")
        self.wait_for_answer()
        expect(get("conversation")).to_contain_text("Fixture response")
        get("settings").click()
        change_model = page.get_by_role("button", name="Change model", exact=True)
        expect(change_model).to_be_enabled()
        change_model.press("Enter")
        self.choose_model()
        expect(get("conversation")).to_contain_text("Synthetic Poe context request")
        get("settings").click()
        get("manage-provider").click()
        self.sign_in(get("account-sign-in"))
        self.choose_model()
        expect(get("conversation").locator(".message")).to_have_count(0)

    def test_poe_change_model_preserves_failed_work(self):
        page = self.page
        get = page.get_by_test_id
        inference_commands = []
        def record_inference(item):
            if item.url.endswith("/api/command") and item.method == "POST":
                command = item.post_data_json.get("type")
                if command in ("send", "retry"):
                    inference_commands.append(command)
        page.on("request", record_inference)
        self.configure(scenario="credits", reset=False)
        get("open").click()
        get("provider-poe").click()
        self.sign_in(get("account-sign-in"))
        selected = self.choose_model()
        question = "Preserve this failed question"
        get("draft").fill(question)
        get("send").press("Enter")
        expect(get("retry")).to_be_visible()
        get("draft").fill("Preserve this unsent follow-up")
        original = json.loads(request(self.url + "/api/state")[1])
        sent = json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"]
        change_model = page.get_by_role("button", name="Change model", exact=True)
        for width in (1280, 320):
            page.set_viewport_size({"width": width, "height": 900})
            expect(change_model).to_have_count(1)
            expect(page.get_by_role("alert")).to_contain_text("credits")
            self.assert_fits_viewport()
            change_model.focus()
            self.capture(f"poe-model-recovery-{width}")
            get("settings").press("Enter")
            expect(change_model).to_have_count(1)
            expect(get("retry")).to_have_count(0)
            expect(page.get_by_role("alert")).to_have_count(0)
            self.assert_fits_viewport()
            get("manage-provider").focus()
            page.keyboard.press("Tab")
            page.keyboard.press("Shift+Tab")
            expect(get("manage-provider")).to_be_focused()
            buttons = page.locator("#app button").evaluate_all("elements => elements.map(element => element.getBoundingClientRect().toJSON())")
            for index, first in enumerate(buttons):
                for second in buttons[index + 1:]:
                    horizontal = min(first["right"], second["right"]) - max(first["left"], second["left"])
                    vertical = min(first["bottom"], second["bottom"]) - max(first["top"], second["top"])
                    self.assertFalse(horizontal > 0 and vertical > 0, "Settings controls overlap")
            self.capture(f"poe-recovery-settings-{width}")
            get("manage-provider").press("Enter")
            expect(get("retry")).to_have_count(0)
            expect(page.get_by_role("alert")).to_have_count(0)
            expect(change_model).to_have_count(0)
            page.get_by_role("button", name="Back", exact=True).press("Enter")
            get("change-provider").press("Enter")
            expect(get("provider-poe")).to_be_visible()
            expect(get("retry")).to_have_count(0)
            expect(page.get_by_role("alert")).to_have_count(0)
            expect(change_model).to_have_count(0)
            page.get_by_role("button", name="Back", exact=True).press("Enter")
            page.get_by_role("button", name="Back to chat", exact=True).press("Enter")
            expect(get("retry")).to_be_visible()
            page.get_by_role("button", name="Change model", exact=True).press("Enter")
            expect(get("model")).to_be_visible()
            expect(get("retry")).to_have_count(0)
            expect(page.get_by_role("alert")).to_have_count(0)
            expect(change_model).to_have_count(0)
            self.assert_fits_viewport()
            self.capture(f"poe-model-recovery-picker-{width}")
            page.get_by_role("button", name="Back", exact=True).press("Enter")
            expect(get("draft")).to_have_value("Preserve this unsent follow-up")
            expect(get("conversation")).to_contain_text(question)
            expect(get("retry")).to_be_visible()
        page.get_by_role("button", name="Change model", exact=True).press("Enter")
        get("model").select_option(selected)
        page.get_by_role("button", name="Open chat", exact=True).press("Enter")
        expect(get("draft")).to_have_value("Preserve this unsent follow-up")
        expect(get("retry")).to_be_visible()
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["messages"], original["messages"])
        get("draft").fill("")
        page.get_by_role("button", name="Change model", exact=True).press("Enter")
        models = json.loads(request(self.url + "/api/state")[1])["models"]
        different = next(model["id"] for model in models if model["id"] != selected)
        get("model").select_option(different)
        page.get_by_role("button", name="Open chat", exact=True).press("Enter")
        expect(get("draft")).to_have_value(question)
        expect(get("conversation").locator(".message")).to_have_count(0)
        expect(get("retry")).to_have_count(0)
        self.assertEqual(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"], sent)
        self.assertEqual(inference_commands, ["send"])

    def test_external_links_use_guarded_native_browser_route(self):
        page = self.page
        get = page.get_by_test_id
        headers = {"Origin": self.url, "X-AIFront-Test": "1"}
        browser_url = self.url + "/api/development/browser"
        self.assertEqual(request(browser_url, "PUT", {"fail": False}, headers)[0], 200)
        get("open").click()
        get("provider-poe").click()
        setup_link = page.get_by_role("link", name="Manage usage")
        expect(setup_link).to_be_visible()

        def activate(link, action):
            before = len(json.loads(request(browser_url)[1])["urls"])
            with page.expect_response(lambda response: response.url.endswith("/api/browser/open")) as response:
                action(link)
            self.assertTrue(response.value.ok)
            self.assertEqual(len(json.loads(request(browser_url)[1])["urls"]), before + 1)
            self.assertEqual(page.url, self.url + "/")
            self.assertEqual(len(self.context.pages), 1)

        activate(setup_link, lambda link: link.press("Enter"))
        self.sign_in(get("account-sign-in"))
        self.choose_model()
        get("settings").click()
        activate(page.get_by_role("link", name="Manage usage"), lambda link: link.click())
        self.assertEqual(request(browser_url, "PUT", {"fail": True}, headers)[0], 200)
        page.get_by_role("link", name="Manage usage").press("Enter")
        expect(page.get_by_role("alert")).to_contain_text("default browser could not open")
        expect(get("retry")).to_have_count(0)
        self.assertEqual(request(browser_url, "PUT", {"fail": False}, headers)[0], 200)
        activate(page.get_by_role("link", name="Manage usage"), lambda link: link.click())
        page.get_by_role("button", name="Back to chat", exact=True).click()
        self.configure(scenario="unsafe", reset=False)
        get("draft").fill("Show safe links")
        get("send").click()
        self.wait_for_answer()
        link = get("conversation").locator('.assistant a[href="https://example.com/guide"]')
        for name, action in (("click", lambda item: item.click()), ("Enter", lambda item: item.press("Enter")),
                             ("middle", lambda item: item.click(button="middle")),
                             ("platform modifier", lambda item: item.click(modifiers=["Meta" if sys.platform == "darwin" else "Control"]))):
            with self.subTest(activation=name):
                activate(link, action)
        self.assertEqual(request(browser_url, "PUT", {"fail": True}, headers)[0], 200)
        with page.expect_response(lambda response: response.url.endswith("/api/browser/open")) as response:
            link.press("Enter")
        self.assertEqual(response.value.status, 502)
        expect(page.get_by_role("alert")).to_contain_text("default browser could not open")
        self.assertEqual(page.url, self.url + "/")
        self.assertEqual(request(browser_url, "PUT", {"fail": False}, headers)[0], 200)
        activate(link, lambda item: item.press("Enter"))
        for url in ("javascript:alert(1)", "file:///tmp/example", "https://user:password@example.com/"):
            self.assertEqual(request(self.url + "/api/browser/open", "POST", {"url": url}, headers)[0], 400)
        for invalid_headers in ({}, {**headers, "Origin": "https://foreign.example"}):
            self.assertEqual(request(self.url + "/api/browser/open", "POST", {"url": "https://example.com/"}, invalid_headers)[0], 403)

    def test_poe_model_catalog_recovery(self):
        page = self.page
        get = page.get_by_test_id
        for scenario, message in (("modelerror", "Models could not be loaded"), ("modelsempty", "No models are available")):
            with self.subTest(scenario=scenario):
                self.configure(scenario=scenario, reset=True)
                page.reload()
                get("open").click()
                get("provider-poe").click()
                self.sign_in(get("account-sign-in"))
                expect(page.get_by_role("alert")).to_contain_text(message)
                expect(get("draft")).to_have_count(0)
                self.assertIsNone(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"])
                self.configure(scenario="success", reset=False)
                page.get_by_role("button", name="Reload models", exact=True).press("Enter")
                self.choose_model()
                expect(get("conversation").locator(".message")).to_have_count(0)

    def test_model_search_and_provider_details(self):
        page = self.page
        get = page.get_by_test_id
        self.configure(scenario="modelsfive", reset=False)
        get("open").click()
        get("provider-poe").click()
        self.sign_in(get("account-sign-in"))
        expect(get("model")).to_be_visible()
        expect(get("model-search")).to_have_count(0)
        self.configure(scenario="modelssix", reset=False)
        self.assertEqual(json.loads(request(self.url + "/api/development")[1])["scenario"], "modelssix")
        with page.expect_response(lambda response: response.url.endswith("/api/command") and response.request.post_data_json.get("type") == "retry-models") as reloaded:
            page.get_by_role("button", name="Reload models", exact=True).click()
        self.assertTrue(reloaded.value.ok)
        expect(get("model-search")).to_be_visible()
        search = get("model-search")
        expect(page.get_by_role("button", name="Open chat", exact=True)).to_be_disabled()
        for width in (1280, 320):
            page.set_viewport_size({"width": width, "height": 1000})
            self.assert_fits_viewport()
            self.capture(f"model-search-initial-{width}")
        mutations = []
        remote = []
        page.on("request", lambda item: mutations.append(item.url) if item.method != "GET" else None)
        page.on("request", lambda item: remote.append(item.url) if not item.url.startswith(self.url) else None)
        for query, model_id in (("EXTRAORDINARILY", "offline-model-6"), ("OFFLINE-MODEL-6", "offline-model-6"), ("ORGANIZATION", "offline-model-6")):
            search.fill(query)
            expect(get("model").locator("option")).to_have_count(2)
            expect(get("model").locator(f'option[value="{model_id}"]')).to_have_count(1)
            expect(get("model-search")).to_be_visible()
        get("model").select_option("offline-model-6")
        details = get("model-details")
        expect(details).to_contain_text("Example publisher with a very long organization name")
        expect(details).to_contain_text("<script>Text is never executable</script>")
        expect(details).to_contain_text("Simulated pricing; no charges")
        expect(details.locator("img, script, iframe, a")).to_have_count(0)
        for width in (1280, 320):
            page.set_viewport_size({"width": width, "height": 1000})
            self.assert_fits_viewport()
            self.capture(f"model-search-details-{width}")
            details.locator("summary").press("Enter")
            self.assert_fits_viewport()
            self.capture(f"model-search-description-expanded-{width}")
            details.locator("summary").press("Enter")
        search.focus()
        search.press("End")
        search.dispatch_event("compositionstart")
        search.evaluate("element => { element.value = 'Organization語'; element.dispatchEvent(new InputEvent('input', {bubbles: true, isComposing: true})); }")
        page.wait_for_timeout(900)
        expect(search).to_be_focused()
        expect(search).to_have_value("Organization語")
        search.dispatch_event("compositionend")
        expect(page.locator("#app")).to_contain_text("No matching models")
        for width in (1280, 320):
            page.set_viewport_size({"width": width, "height": 1000})
            self.assert_fits_viewport()
            self.capture(f"model-search-empty-{width}")
        page.get_by_role("button", name="Clear search", exact=True).press("Enter")
        expect(search).to_be_focused()
        expect(get("model").locator("option")).to_have_count(7)
        self.assertEqual(mutations, [])
        get("model").select_option("offline-model-6")
        self.configure(scenario="modelsfive", reset=False)
        with page.expect_response(lambda response: response.url.endswith("/api/command") and response.request.post_data_json.get("type") == "retry-models"):
            page.get_by_role("button", name="Reload models", exact=True).click()
        expect(get("model-search")).to_have_count(0)
        expect(get("model").locator("option")).to_have_count(6)
        expect(page.get_by_role("button", name="Open chat", exact=True)).to_be_disabled()
        expect(get("model-details")).to_have_count(0)
        self.configure(scenario="modelssix", reset=False)
        with page.expect_response(lambda response: response.url.endswith("/api/command") and response.request.post_data_json.get("type") == "retry-models"):
            page.get_by_role("button", name="Reload models", exact=True).click()
        expect(get("model-search")).to_be_visible()
        mutations.clear()
        get("model").select_option("offline-model-2")
        expect(details).not_to_contain_text("organization name")
        page.get_by_role("button", name="Open chat", exact=True).press("Enter")
        expect(get("draft")).to_be_focused()
        self.assertEqual(mutations, [self.url + "/api/command"])
        self.assertEqual(remote, [])
        self.assertIsNone(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"])
        get("draft").fill("Keep this unsent question while finding a model")
        page.get_by_role("button", name="Change model", exact=True).click()
        search.fill("organization")
        page.get_by_role("button", name="Reload models", exact=True).press("Enter")
        expect(search).to_have_value("organization")
        expect(get("model-details")).to_contain_text("offline-model-2")
        status, _ = request(self.url + "/api/command", "POST", {"type": "choose-model", "id": "missing-model"},
                            {"Origin": self.url, "X-AIFront-Test": "1"})
        self.assertEqual(status, 200)
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["activeModelId"], "offline-model-2")
        page.get_by_role("button", name="Back", exact=True).press("Enter")
        expect(get("draft")).to_have_value("Keep this unsent question while finding a model")
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["activeModelId"], "offline-model-2")
        get("settings").click()
        get("change-provider").click()
        get("provider-codex").click()
        page.get_by_role("button", name="Back", exact=True).click()
        get("provider-poe").click()
        page.get_by_role("button", name="Change model", exact=True).click()
        expect(search).to_have_value("")
        expect(get("model").locator("option")).to_have_count(7)
        page.get_by_role("button", name="Back", exact=True).click()
        expect(get("draft")).to_have_value("Keep this unsent question while finding a model")

    def test_account_sign_in_recovery(self):
        get = self.page.get_by_test_id
        for scenario, text in (("signinerror", "plan permission"), ("signinexpired", "expired"), ("signinslow", None)):
            get("scenario").select_option(scenario)
            get("open").click()
            get("provider-chatgpt").click()
            self.sign_in(get("account-sign-in"))
            if text:
                expect(self.page.locator("#app .error")).to_contain_text(text)
            else:
                self.page.get_by_role("button", name="Cancel sign-in", exact=True).click()
                expect(self.page.locator("#app .error")).to_contain_text("cancelled")
            expect(get("account-sign-in")).to_be_visible()
            self.assertEqual(json.loads(request(self.url + "/api/state")[1])["screen"], "Setup")

    def test_active_provider_selection_preserves_chat(self):
        page = self.page
        get = page.get_by_test_id
        self.enter_chat()
        get("draft").fill("Synthetic conversation")
        get("send").click()
        self.wait_for_answer()
        get("draft").fill("Unsent synthetic draft")
        page.wait_for_function("async () => (await (await fetch('/api/state')).json()).draft === 'Unsent synthetic draft'")
        before = json.loads(request(self.url + "/api/state")[1])
        last_request = json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"]
        get("settings").click()
        get("change-provider").click()
        get("provider-codex").press("Enter")
        expect(get("draft")).to_be_focused()
        expect(get("draft")).to_have_value("Unsent synthetic draft")
        after = json.loads(request(self.url + "/api/state")[1])
        self.assertEqual(after["messages"], before["messages"])
        self.assertEqual(after["activeProvider"], before["activeProvider"])
        self.assertEqual(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"], last_request)

    def test_saved_account_switch_and_cancel(self):
        page = self.page
        get = page.get_by_test_id
        launches = []
        self.context.on("request", lambda req: launches.append(req.url) if req.url.endswith("/api/account/start") else None)
        get("open").click()
        get("provider-chatgpt").click()
        self.sign_in(get("account-sign-in"))
        expect(get("draft")).to_be_visible()
        get("draft").fill("Keep this conversation")
        get("send").click()
        self.wait_for_answer()
        get("draft").fill("Preserved account draft")
        page.wait_for_function("async () => (await (await fetch('/api/state')).json()).draft === 'Preserved account draft'")
        before = json.loads(request(self.url + "/api/state")[1])
        last_request = json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"]
        get("settings").click()
        page.get_by_role("button", name="Choose provider", exact=True).click()
        get("provider-chatgpt").press("Enter")
        expect(get("draft")).to_be_focused()
        expect(get("draft")).to_have_value("Preserved account draft")
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["messages"], before["messages"])
        self.assertEqual(len(launches), 1)
        get("settings").click()
        get("manage-provider").click()
        for width in (1280, 390, 320):
            page.set_viewport_size({"width": width, "height": 900})
            self.assert_fits_viewport()
            self.capture(f"chatgpt-saved-account-{width}")
        page.get_by_role("button", name="Open chat as Demo account 1").press("Enter")
        expect(get("draft")).to_be_focused()
        expect(get("draft")).to_have_value("Preserved account draft")
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["messages"], before["messages"])
        self.assertEqual(json.loads(request(self.url + "/api/development")[1])["lastFixtureRequest"], last_request)
        self.assertEqual(len(launches), 1)
        get("settings").click()
        get("manage-provider").click()
        self.configure(scenario="signinslow", reset=False)
        self.sign_in(get("account-sign-in"))
        page.get_by_role("button", name="Cancel sign-in", exact=True).click()
        page.get_by_role("button", name="Back", exact=True).click()
        page.get_by_role("button", name="Back to chat", exact=True).click()
        expect(get("conversation")).to_contain_text("Keep this conversation")
        expect(get("draft")).to_have_value("Preserved account draft")
        get("settings").click()
        get("manage-provider").click()
        self.configure(scenario="success", reset=False)
        self.sign_in(get("account-sign-in"))
        expect(get("draft")).to_be_visible()
        expect(get("conversation").locator(".message")).to_have_count(0)
        get("settings").click()
        expect(page.locator("#app")).to_contain_text("Demo account 2")
        get("manage-provider").click()
        expect(page.locator(".saved-account")).to_have_count(2)
        for width in (1280, 390, 320):
            page.set_viewport_size({"width": width, "height": 900})
            self.assert_fits_viewport()
            self.capture(f"chatgpt-saved-accounts-{width}")

    def test_account_sign_in_and_disconnect(self):
        page = self.page
        get = page.get_by_test_id
        get("open").click()
        get("provider-chatgpt").click()
        expect(get("account-sign-in")).to_have_text("Continue with ChatGPT")
        expect(get("path")).to_have_count(0)
        page.set_viewport_size({"width": 390, "height": 844})
        self.assertLessEqual(page.evaluate("document.documentElement.scrollWidth"), 390)
        self.capture("chatgpt-setup-narrow")
        self.sign_in(get("account-sign-in"))
        expect(get("draft")).to_be_visible()
        get("draft").fill("Preserved account draft")
        page.get_by_role("button", name="Close", exact=True).click()
        get("open").click()
        expect(get("draft")).to_have_value("Preserved account draft")
        page.set_viewport_size({"width": 1280, "height": 900})
        get("settings").click()
        expect(page.locator("#app")).to_contain_text("Using ChatGPT plan")
        self.capture("chatgpt-settings-desktop")
        page.get_by_role("button", name="Disconnect account", exact=True).click()
        expect(get("provider-chatgpt")).to_be_visible()
        state = json.loads(request(self.url + "/api/state")[1])
        self.assertIsNone(state["activeProvider"])
        self.assertNotIn("authorizationUrl", json.dumps(state))
        get("provider-chatgpt").click()
        saved = page.get_by_role("button", name="Continue with ChatGPT as Demo account 1")
        expect(saved).to_be_visible()
        expect(page.locator("#app")).to_contain_text("sign in again")
        self.configure(scenario="signinerror", reset=False)
        self.sign_in(saved)
        expect(page.locator("#app .error")).to_contain_text("plan permission")
        self.assertEqual(json.loads(request(self.url + "/api/state")[1])["screen"], "Setup")

    def test_http_boundary(self):
        valid = {"Origin": self.url, "X-AIFront-Test": "1"}
        self.assertEqual(request(self.url + "/api/command", "POST", {"type": "open"}, {**valid, "Origin": "https://foreign.example"})[0], 403)
        self.assertEqual(request(self.url + "/api/command", "POST", {"type": "open"}, {**valid, "Host": "foreign.example"})[0], 403)
        self.assertEqual(request(self.url + "/api/command", "POST", {"type": "open"})[0], 403)
        self.assertEqual(request(self.url + "/api/command", "POST", {"type": "x" * 70000}, valid)[0], 413)
        for headers in ({}, {**valid, "Origin": "https://foreign.example"}):
            self.assertEqual(request(self.url + "/api/account/start", "POST", {"provider": "poe"}, headers)[0], 403)


if __name__ == "__main__":
    unittest.main(verbosity=2)
