# Unity AI-front example

Open this project with Unity 6000.6.8f1 after staging the portable libraries as described in the [package guide](../com.ithinker.gamechat/README.md). Run the GameChatDemo scene. The host's checkpoint and the AI-front button are separate controls.

Default mode is explicitly offline. Choose **Offline provider**, then **Open chat**. Send a question to see a normalized simulated answer with the automatically captured checkpoint. The words `error` and `slow` exercise inline recovery and Stop. **Offline account provider** demonstrates a saved simulated account and a seven-entry model catalog, including local search and provider-supplied details. Fixtures live only in the example and are not packaged provider adapters.

Launch a built player with `--aifront-real` to show the installed Codex/Copilot catalog. This route uses the user's official clients and subscription, with no API-key fallback. No inference occurs merely by opening or configuring the panel. Live requests require the applicable owner authorization. The existing focused Codex authorization does not authorize other providers.

The example adds no AI-front executable or server to the player. `BuildDemo.Run` supports the existing `GAMECHAT_BUILD_TARGET`, `GAMECHAT_BUILD_PATH` and `GAMECHAT_BACKEND` environment variables. Provider distribution eligibility and application licensing remain separate from an engine build.
