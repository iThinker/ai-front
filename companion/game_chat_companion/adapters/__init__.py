"""Provider adapter registry."""

from .base import ProviderAdapter, ProviderError
from .chatgpt import ChatGPTAdapter
from .claude import ClaudeAdapter
from .gemini import GeminiAdapter
from .grok import GrokAdapter
from .deepseek import DeepSeekAdapter
from .muse import MuseAdapter


def create_adapters(**chatgpt_options):
    adapters = [ChatGPTAdapter(**chatgpt_options), ClaudeAdapter(), GeminiAdapter(),
                GrokAdapter(), DeepSeekAdapter(), MuseAdapter()]
    return {adapter.descriptor["id"]: adapter for adapter in adapters}
