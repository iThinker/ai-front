import argparse
import sys

from .providers import ProviderManager
from .server import CompanionServer


def main() -> int:
    parser = argparse.ArgumentParser(description="Run the local Game Chat desktop development companion.")
    parser.add_argument("--port", type=int, default=47653)
    parser.add_argument("--enable-chatgpt-preview", action="store_true",
                        help="Enable Sign in with ChatGPT for eligible open-source/local applications.")
    args = parser.parse_args()
    if not 1024 <= args.port <= 65535:
        parser.error("--port must be between 1024 and 65535")
    provider = ProviderManager(callback_url="http://127.0.0.1:%d/auth/callback" % args.port,
                               enabled=args.enable_chatgpt_preview)
    try:
        server = CompanionServer(("127.0.0.1", args.port), provider)
    except OSError:
        print("Cannot bind the companion port. Stop the other companion or choose another --port.", file=sys.stderr)
        return 1
    print("Game Chat companion ready at %s. Open chat from the Unity launcher." % server.origin, flush=True)
    print("Conversations stay in memory. Sign-in is saved only if you opt in. Press Ctrl+C to stop.", flush=True)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()
    return 0


if __name__ == "__main__":
    sys.exit(main())
