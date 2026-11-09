# Unity Game Chat sample

Open this folder in Unity **6000.6.8f1** or a compatible Unity 6 editor. The [manifest](Packages/manifest.json) references the repository's local Game Chat package and enables its EditMode tests.

Choose **GameObject → Game Chat → AI Chat Launcher**, enter Play mode, and click **AI Chat**. Start the local companion using the repository [instructions](../../README.md), then choose **Open companion**. Without the companion, use the explicit website fallback; it sends no game context.

For runtime configuration and a state snapshot, import the package's **Minimal integration** sample through Package Manager and add `GameChatExample` to an empty GameObject instead of creating a separate launcher.

Run the package's tests through **Window → General → Test Runner → EditMode**. This project contains no paid assets, provider credentials, model names, or live-inference tests.

## Loopback smoke check

With the companion running, Unity batch mode can call `-executeMethod CompanionSmokeCheck.Run` to verify that this project's HTTP settings permit the local bridge. The command exits with a nonzero code if the companion cannot be reached. This check makes no AI request.

Open `Assets/Scenes/GameChatDemo.unity` and enter Play mode to try the configured provider chooser and advance its sample checkpoint. The demo shares no state with a provider without explicit companion consent. Offline builds can be created with `python3 scripts/qa_unity.py StandaloneOSX --backend Mono` or `python3 scripts/qa_unity.py WebGL` from the repository root. The WebGL build demonstrates compilation only; the local companion bridge is desktop-only.
