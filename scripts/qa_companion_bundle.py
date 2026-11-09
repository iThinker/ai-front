#!/usr/bin/env python3
"""Smoke-test a packaged companion without provider login or inference."""
import json
import socket
import subprocess
import sys
import time
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen

root = Path(__file__).resolve().parent.parent
binary = Path(sys.argv[1]) if len(sys.argv) > 1 else root / ".local/companion-package/dist" / ("game-chat-companion.exe" if sys.platform == "win32" else "game-chat-companion")
with socket.socket() as sock:
    sock.bind(("127.0.0.1", 0))
    port = sock.getsockname()[1]
process = subprocess.Popen([str(binary), "--port", str(port)], stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
try:
    origin = "http://127.0.0.1:%d" % port
    for attempt in range(100):
        if process.poll() is not None:
            raise RuntimeError("Companion exited: " + process.stderr.read().decode(errors="replace"))
        try:
            with urlopen(origin + "/health", timeout=1) as response:
                health = json.load(response)
            break
        except (URLError, TimeoutError):
            time.sleep(0.1)
    else:
        raise RuntimeError("Companion did not become ready")
    if health != {"protocolVersion": 1, "ready": True}:
        raise RuntimeError("Unexpected health response: %r" % health)
    for path in ("/", "/app.js", "/style.css"):
        with urlopen(origin + path, timeout=2) as response:
            if response.status != 200 or not response.read():
                raise RuntimeError("Missing bundled asset: " + path)
    request = Request(origin + "/v1/game-sessions", data=b"{", headers={"Content-Type": "application/json"}, method="POST")
    try:
        urlopen(request, timeout=2)
        raise RuntimeError("Malformed request was accepted")
    except HTTPError as error:
        if error.code != 400 or b"Traceback" in error.read():
            raise RuntimeError("Malformed request did not fail safely") from error
    print("Bundled companion health, web assets and malformed-request handling passed; no provider request made.")
finally:
    process.terminate()
    try:
        process.wait(timeout=5)
    except subprocess.TimeoutExpired:
        process.kill()
        process.wait()
