#!/usr/bin/env python3
"""Explicitly run one owner-authorized Codex request through the sample app."""
import argparse
import json
import os
from pathlib import Path

from playwright.sync_api import expect
from run import ROOT, SampleAppTests, request


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run-one-live-codex", action="store_true", required=True)
    location = parser.add_mutually_exclusive_group()
    location.add_argument("--codex-path")
    location.add_argument("--auto-discover", action="store_true", help="Use only the app's automatic executable discovery")
    args = parser.parse_args()
    configured = None if args.auto_discover else args.codex_path or os.environ.get("AIFRONT_CODEX_PATH")
    path = Path(configured) if configured else None
    if not args.auto_discover and (path is None or not path.is_absolute() or not path.is_file()):
        parser.error("Use --auto-discover, or supply an existing absolute file with --codex-path or AIFRONT_CODEX_PATH")
    app = SampleAppTests
    app.setUpClass()
    context = app.browser.new_context()
    result = {"provider": "Codex", "mode": "installed", "autoDiscovery": args.auto_discover, "requests": 0, "success": False}
    try:
        page = context.new_page()
        page.goto(app.url)
        get = page.get_by_test_id
        page.locator("#developerTools > summary").click()
        get("mode").select_option("installed")
        expect(page.locator("#modeBadge")).to_contain_text("INSTALLED CLIENTS")
        get("context").fill('{"application":"AI-front test app","status":"ready"}')
        get("guidance").fill("Answer briefly using the supplied context.")
        get("apply-context").click()
        expect(page.locator("#devStatus")).to_contain_text("saved for the next message")
        get("open").click()
        get("provider-codex").click()
        if args.auto_discover:
            setup = json.loads(request(app.url + "/api/state")[1])
            if setup["candidatePathStatus"] != "Found" or not get("path").input_value():
                raise AssertionError("Codex installation was not found automatically; no live request was sent")
            result["pathStatus"] = setup["candidatePathStatus"]
            result["pathSource"] = setup["candidatePathSource"]
        else:
            get("path").fill(str(path))
        get("use-provider").click()
        expect(get("draft")).to_be_visible(timeout=30000)
        ready = json.loads(request(app.url + "/api/state")[1])
        if ready["readiness"] != "Ready" or ready["messages"]:
            raise AssertionError("Setup must verify login and make no inference request")
        result["readiness"] = ready["readiness"]
        get("draft").fill("What app am I using?")
        result["requests"] = 1
        get("send").click()
        expect(get("conversation").locator(".assistant")).to_be_visible(timeout=120000)
        expect(get("waiting")).to_have_count(0, timeout=120000)
        response = get("conversation").locator(".assistant").last.inner_text()
        result["response"] = response
        completed = json.loads(request(app.url + "/api/state")[1])
        assistant = next(message for message in reversed(completed["messages"]) if message["role"] == "assistant")
        result["responseContent"] = {key: assistant[key] for key in ("text", "format", "plainText")}
        result["success"] = "ai-front test app" in response.lower()
        if not result["success"]:
            raise AssertionError("Response did not identify the application from automatic context")
        page.locator("#developerTools").evaluate("element => element.open = false")
        screenshots = ROOT / ".local/test-results/aifront"
        screenshots.mkdir(parents=True, exist_ok=True)
        page.screenshot(path=str(screenshots / "live-codex-chat.png"), full_page=True)
    finally:
        output = ROOT / ".local/test-results/aifront-live.json"
        output.parent.mkdir(parents=True, exist_ok=True)
        output.write_text(json.dumps(result, indent=2) + "\n")
        context.close()
        app.tearDownClass()
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
