import unittest
from contextlib import nullcontext
from types import SimpleNamespace
from unittest.mock import Mock

from game_chat_companion.providers import ProviderError, ProviderManager
from game_chat_companion.adapters.base import CancellationToken
from game_chat_companion.oauth import RESOURCE


def event(kind, **fields):
    return SimpleNamespace(type=kind, **fields)


class ProviderTests(unittest.TestCase):
    def setUp(self):
        self.oauth = Mock()
        self.oauth.authorization.return_value = ("private-bearer", 1)
        self.oauth.is_current.return_value = True
        self.oauth.status.return_value = {"authenticated": True, "planEnabled": True, "pending": False}
        self.transport = Mock()
        self.transport.request.return_value = {"models": [
            {"slug": "future-choice", "display_name": "Provider's current choice", "visibility": "list"},
            {"slug": "hidden-choice", "display_name": "Hidden", "visibility": "hidden"},
            {"slug": "another-choice", "display_name": "Another choice", "visibility": "list"},
        ]}
        self.client = Mock()
        self.factory = Mock(return_value=nullcontext(self.client))
        self.manager = ProviderManager(enabled=True, oauth=self.oauth,
                                       transport=self.transport, client_factory=self.factory)
        self.manager.list_models()
        self.messages = [{"role": "user", "content": "How do I open this gate?"}]

    def stream(self, events):
        self.client.responses.create.return_value = nullcontext(iter(events))

    def test_discovery_preserves_visible_provider_order_and_requires_user_selection(self):
        models = self.manager.list_models()
        self.assertEqual([model["id"] for model in models], ["future-choice", "another-choice"])
        self.assertEqual(models[0]["label"], "Provider's current choice")
        self.transport.request.assert_called_with(RESOURCE + "/models", token="private-bearer")
        with self.assertRaises(ProviderError):
            self.manager.send(self.messages, "invented-model")
        self.factory.assert_not_called()
        models[0]["id"] = "mutated"
        self.assertEqual(self.manager.status()["chatgpt"]["models"][0]["id"], "future-choice")

    def test_stream_request_uses_only_supported_fields_and_waits_for_completion(self):
        self.stream([event("response.output_text.delta", delta="Find "),
                     event("response.output_text.delta", delta="the key."), event("response.completed")])
        result = self.manager.send(self.messages, "future-choice", "Avoid spoilers.")
        self.assertEqual(result, "Find the key.")
        self.client.responses.create.assert_called_once_with(
            model="future-choice", input=self.messages, instructions="Avoid spoilers.", store=False, stream=True)
        self.factory.assert_called_once_with("private-bearer")

    def test_failed_incomplete_interrupted_and_overlarge_streams_never_return_partial_text(self):
        scenarios = [
            ([event("response.failed", response=SimpleNamespace(error=SimpleNamespace(
                code="subscription_sharing_usage_limit_exceeded", message="private provider text")))],
             "subscription_sharing_usage_limit_exceeded"),
            ([event("response.incomplete")], "response_incomplete"),
            ([], "stream_interrupted"),
            ([event("error", code="subscription_sharing_usage_unavailable")], "subscription_sharing_usage_unavailable"),
            ([event("response.output_text.delta", delta="x" * 131073)], "response_too_large"),
        ]
        for events, code in scenarios:
            with self.subTest(code=code):
                self.stream([event("response.output_text.delta", delta="private partial answer"), *events])
                with self.assertRaises(ProviderError) as error:
                    self.manager.send(self.messages, "future-choice")
                self.assertEqual(error.exception.code, code)
                self.assertNotIn("private", str(error.exception))

    def test_stream_reports_deltas_only_until_success_or_failure(self):
        self.stream([event("response.output_text.delta", delta="hello"), event("response.completed")])
        self.assertEqual(list(self.manager.stream_reply(self.messages, "future-choice")),
                         [{"type": "delta", "text": "hello"}, {"type": "completed"}])
        self.stream([event("response.output_text.delta", delta="partial"), event("response.incomplete")])
        response = self.manager.stream_reply(self.messages, "future-choice")
        self.assertEqual(next(response), {"type": "delta", "text": "partial"})
        with self.assertRaises(ProviderError) as error:
            next(response)
        self.assertEqual(error.exception.code, "response_incomplete")

    def test_cancellation_before_and_during_stream_closes_it(self):
        token = CancellationToken()
        token.cancel()
        with self.assertRaises(ProviderError) as error:
            list(self.manager.stream_reply(self.messages, "future-choice", cancellation=token))
        self.assertEqual(error.exception.code, "response_cancelled")
        self.factory.assert_not_called()

        class Stream:
            def __init__(self):
                self.closed = False

            def __enter__(self):
                return self

            def __exit__(self, *args):
                self.close()

            def __iter__(self):
                yield event("response.output_text.delta", delta="partial")
                if self.closed:
                    raise OSError("private network details")
                yield event("response.completed")

            def close(self):
                self.closed = True

        stream = Stream()
        self.client.responses.create.return_value = stream
        token = CancellationToken()
        response = self.manager.stream_reply(self.messages, "future-choice", cancellation=token)
        self.assertEqual(next(response)["text"], "partial")
        token.cancel()
        self.assertTrue(stream.closed)
        with self.assertRaises(ProviderError) as error:
            next(response)
        self.assertEqual(error.exception.code, "response_cancelled")
        self.assertNotIn("private", str(error.exception))

    def test_response_limit_counts_utf8_bytes(self):
        self.stream([event("response.output_text.delta", delta="é" * 65537)])
        with self.assertRaises(ProviderError) as error:
            list(self.manager.stream_reply(self.messages, "future-choice"))
        self.assertEqual(error.exception.code, "response_too_large")

    def test_api_error_with_unstructured_body_is_sanitized_and_not_retried(self):
        exception = RuntimeError("private-token and conversation")
        exception.status_code = 403
        exception.body = {"detail": "private provider diagnostics"}
        self.client.responses.create.side_effect = exception
        with self.assertRaises(ProviderError) as error:
            self.manager.send(self.messages, "future-choice")
        self.assertEqual(error.exception.code, "access_restricted")
        self.assertNotIn("private", str(error.exception))
        self.client.responses.create.assert_called_once()

    def test_logout_during_stream_discards_answer_and_catalog_is_not_reused(self):
        self.stream([event("response.output_text.delta", delta="answer"), event("response.completed")])
        self.oauth.is_current.return_value = False
        with self.assertRaises(ProviderError) as error:
            self.manager.send(self.messages, "future-choice")
        self.assertEqual(error.exception.code, "account_changed")
        self.oauth.is_current.return_value = True
        self.oauth.authorization.return_value = ("new-account-bearer", 2)
        with self.assertRaises(ProviderError) as error:
            self.manager.send(self.messages, "future-choice")
        self.assertEqual(error.exception.code, "model_selection_required")

    def test_malformed_catalog_and_missing_models_cannot_fall_back_to_hardcoded_model(self):
        for body in ({"data": [{"id": "unrelated-api-model"}]}, {"models": []}):
            with self.subTest(body=body):
                self.transport.request.return_value = body
                with self.assertRaises(ProviderError):
                    self.manager.list_models()
                with self.assertRaises(ProviderError):
                    self.manager.send(self.messages, "future-choice")

    def test_disabled_integration_and_unsupported_tools_never_reach_inference(self):
        disabled = ProviderManager(enabled=False, oauth=self.oauth,
                                   transport=self.transport, client_factory=self.factory)
        self.assertEqual(disabled.status()["chatgpt"]["mode"], "website")
        self.assertEqual(disabled.status()["claude"]["mode"], "website")
        for operation in (disabled.begin_login, lambda: disabled.send(self.messages, "future-choice")):
            with self.assertRaises(ProviderError):
                operation()
        for messages in ([{"role": "system", "content": "tool instructions"}],
                         [{"role": "user", "content": "text", "tools": ["shell"]}]):
            with self.assertRaises(ProviderError):
                self.manager.send(messages, "future-choice")
        self.factory.assert_not_called()


if __name__ == "__main__":
    unittest.main()
