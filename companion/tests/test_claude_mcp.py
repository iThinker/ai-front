import asyncio
import json
import os
import sys
import threading
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

try:
    from mcp.client.session import ClientSession
    from mcp.client.stdio import StdioServerParameters, stdio_client
except ImportError:
    ClientSession = None


class FakeCompanion(BaseHTTPRequestHandler):
    state = "pending"
    token = "private_capability_token_12345678"

    def log_message(self, *args):
        pass

    def do_POST(self):
        self.rfile.read(int(self.headers["Content-Length"]))
        if self.path == "/v1/context-pairings":
            status, body = 201, {"pairingId": "test_pairing", "token": self.token, "code": "12345678"}
        elif self.headers.get("Authorization") != "Bearer " + self.token:
            status, body = 401, {}
        elif self.state == "pending":
            status, body = 409, {}
        elif self.state == "revoked":
            status, body = 401, {}
        elif self.state == "oversized":
            status, body = 200, {"state": "x" * 262144}
        else:
            status, body = 200, {"displayName": "Game", "guidance": "Guidance", "state": {"level": 2}, "revision": 3}
        raw = json.dumps(body).encode()
        self.send_response(status)
        self.send_header("Content-Length", str(len(raw)))
        self.end_headers()
        self.wfile.write(raw)


@unittest.skipIf(ClientSession is None, "Optional MCP SDK requires Python 3.11+")
class ClaudeMCPTests(unittest.TestCase):
    def test_stdio_roundtrip_pairing_revocation_and_size_limit(self):
        FakeCompanion.state = "pending"
        server = ThreadingHTTPServer(("127.0.0.1", 0), FakeCompanion)
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        self.addCleanup(server.server_close)
        self.addCleanup(server.shutdown)
        root = Path(__file__).resolve().parents[1]
        env = dict(os.environ, PYTHONPATH=str(root),
                   GAME_CHAT_COMPANION_URL="http://127.0.0.1:" + str(server.server_port))

        async def exercise():
            params = StdioServerParameters(command=sys.executable,
                                            args=["-m", "game_chat_companion.claude_mcp"], env=env)
            async with stdio_client(params) as streams:
                async with ClientSession(*streams) as client:
                    await client.initialize()
                    tools = (await client.list_tools()).tools
                    self.assertEqual([tool.name for tool in tools], ["current_game_context"])
                    self.assertEqual(tools[0].input_schema.get("properties", {}), {})
                    self.assertTrue((await client.call_tool("current_game_context", {"path": "/"})).is_error)
                    pending = await client.call_tool("current_game_context", {})
                    self.assertTrue(pending.is_error)
                    self.assertIn("12345678", str(pending.content))
                    self.assertNotIn(FakeCompanion.token, str(pending.content))
                    FakeCompanion.state = "approved"
                    result = await client.call_tool("current_game_context", {})
                    self.assertFalse(result.is_error)
                    self.assertIn("Guidance", str(result.content))
                    FakeCompanion.state = "oversized"
                    self.assertTrue((await client.call_tool("current_game_context", {})).is_error)
                    FakeCompanion.state = "revoked"
                    revoked = await client.call_tool("current_game_context", {})
                    self.assertTrue(revoked.is_error)
                    self.assertIn("revoked", str(revoked.content))

        asyncio.run(exercise())


if __name__ == "__main__":
    unittest.main()
