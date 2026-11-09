from ..base import WebsiteAdapter


class ClaudeAdapter(WebsiteAdapter):
    def __init__(self):
        super().__init__({"id": "claude", "label": "Claude", "site": 'https://claude.ai',
                          "externalContext": {"mode": "claude_desktop_mcp", "setupRequired": True},
                          "authenticationModes": {"consumerAccount": "unavailable", "apiKey": "unavailable"},
                          "capabilities": {"modelDiscovery": False, "inference": False,
                                           "streaming": False, "cancellation": False}})
