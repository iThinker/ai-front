# Unity AI-front example

Open this project with Unity 6000.6.8f1 after staging the portable libraries as described in the [package guide](../com.ithinker.gamechat/README.md). Run the GameChatDemo scene. The host's checkpoint and the AI-front button are separate controls.

Default mode is explicitly offline. Choose **Offline provider**, then **Open chat**. Send a question to see a normalized simulated answer with the automatically captured checkpoint. The words `error` and `slow` exercise inline recovery and Stop. **Offline account provider** demonstrates a saved simulated account and a seven-entry model catalog, including local search and provider-supplied details. Fixtures live only in the example and are not packaged provider adapters.

Launch a built player with `--aifront-real` to show direct ChatGPT first and the available Codex/Copilot routes. ChatGPT uses browser sign-in and the user’s eligible plan; CLI routes use the user’s official client and subscription, with no API-key fallback. No inference occurs merely by opening or configuring the panel. Live requests require the applicable owner authorization. Authorization for one provider does not authorize another.

The example adds no AI-front executable or server to the player. `BuildDemo.Run` supports the existing `GAMECHAT_BUILD_TARGET`, `GAMECHAT_BUILD_PATH` and `GAMECHAT_BACKEND` environment variables. Provider distribution eligibility and application licensing remain separate from an engine build.

Native evidence automation is opt-in: launch a windowed player with `--aifront-qa <absolute-output-folder>` for the offline screen journey and desktop/320px captures. `--aifront-cli-fixture <absolute-path-to-Tools/codex-offline-fixture.sh>` adds a native installed-client protocol check on macOS Mono without contacting a provider. The helper uses a disposable settings file for each run. `--aifront-live` is reserved for an explicitly authorized single synthetic Codex request; it is never a default check or automatic retry.

macOS IL2CPP uses the native process plugin with the same Codex adapter as Mono. The local native library is built with `engines/unity/native/build.sh`; it is automatically included by the package export helper on macOS. Windows IL2CPP remains unavailable pending its native transport. The default Mono path remains supported separately.

`--aifront-direct-fixture --aifront-qa <absolute-output-folder>` exercises the actual direct ChatGPT adapter with synthetic HTTP and memory credentials, plus a unique synthetic Keychain namespace that is deleted afterwards. It checks expired saved-account refresh with a signed refreshed identity, saved-account reuse, fresh context, exact inference counts, completed/interrupted streams, usage-limit recovery, Stop/close, preserved drafts and desktop/320px screens. It never reads real registrations or contacts a provider.
