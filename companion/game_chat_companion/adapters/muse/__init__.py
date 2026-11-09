from ..base import WebsiteAdapter


class MuseAdapter(WebsiteAdapter):
    def __init__(self):
        super().__init__({"id": "muse", "label": "Muse", "site": None,
                          "authenticationModes": {"consumerAccount": "unavailable", "apiKey": "unavailable"},
                          "capabilities": {"modelDiscovery": False, "inference": False,
                                           "streaming": False, "cancellation": False}})
