from ..base import WebsiteAdapter


class GeminiAdapter(WebsiteAdapter):
    def __init__(self):
        super().__init__({"id": "gemini", "label": "Gemini", "site": 'https://gemini.google.com',
                          "authenticationModes": {"consumerAccount": "unavailable", "apiKey": "unavailable"},
                          "capabilities": {"modelDiscovery": False, "inference": False,
                                           "streaming": False, "cancellation": False}})
