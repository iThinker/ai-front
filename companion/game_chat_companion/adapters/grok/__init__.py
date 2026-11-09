from ..base import WebsiteAdapter


class GrokAdapter(WebsiteAdapter):
    def __init__(self):
        super().__init__({"id": "grok", "label": "Grok", "site": 'https://grok.com',
                          "authenticationModes": {"consumerAccount": "unavailable", "apiKey": "unavailable"},
                          "capabilities": {"modelDiscovery": False, "inference": False,
                                           "streaming": False, "cancellation": False}})
