import unittest

from game_chat_companion.providers import ProviderError, ProviderManager


class AdapterContractTests(unittest.TestCase):
    def test_registry_and_website_adapters(self):
        manager = ProviderManager()
        statuses = manager.status()
        self.assertEqual(set(statuses), {"chatgpt", "claude", "gemini", "grok", "deepseek", "muse"})
        for provider_id, status in statuses.items():
            with self.subTest(provider=provider_id):
                self.assertEqual(status["id"], provider_id)
                self.assertTrue(status["label"])
                self.assertEqual(status["authenticationModes"]["apiKey"], "unavailable")
                self.assertEqual(set(status["capabilities"]),
                                 {"modelDiscovery", "inference", "streaming", "cancellation"})
                self.assertIs(manager.get_adapter(provider_id), manager.get_adapter(provider_id))
                if provider_id != "chatgpt":
                    self.assertFalse(status["capabilities"]["inference"])
                    for operation in (lambda: manager.begin_login(provider_id),
                                      lambda: manager.list_models(provider_id),
                                      lambda: manager.send([], "", provider_id=provider_id)):
                        with self.assertRaises(ProviderError) as error:
                            operation()
                        self.assertEqual(error.exception.code, "integration_unavailable")
        self.assertIsNone(statuses["muse"]["site"])
        statuses["claude"]["capabilities"]["inference"] = True
        self.assertFalse(manager.status()["claude"]["capabilities"]["inference"])
        with self.assertRaises(ProviderError) as error:
            manager.get_adapter("unknown")
        self.assertEqual(error.exception.code, "unknown_provider")


if __name__ == "__main__":
    unittest.main()
