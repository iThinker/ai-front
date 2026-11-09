from ..base import WebsiteAdapter


class DeepSeekAdapter(WebsiteAdapter):
    def __init__(self):
        super().__init__({"id": "deepseek", "label": "DeepSeek", "site": 'https://chat.deepseek.com',
                          "authenticationModes": {"consumerAccount": "unavailable", "apiKey": "unavailable"},
                          "capabilities": {"modelDiscovery": False, "inference": False,
                                           "streaming": False, "cancellation": False}})
