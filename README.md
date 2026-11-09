# Game Chat

Game Chat aims to be a reusable multi-engine plugin/SDK for independent game developers, starting with Unity and planning for other engines. Players use their own eligible AI accounts or subscriptions; game developers and the SDK vendor do not pay for player requests. Provider access and distribution rights still need qualification. See the [product brief](docs/PRODUCT.md).

The intended experience keeps chat in the game and, with explicit player consent, automatically supplies read-only structured JSON game context when chat opens. Players can review and control context sharing. The release should not require a companion executable, a separate dependency download, a developer-operated relay, or a shared billable secret.

**Current status:** the existing implementation is an optional research prototype with a separate local companion. The intended source-only runtime and in-game login experience are not implemented yet and require migration. This build is not ready for Asset Store submission. See [feature goals and prototype evidence](docs/FEATURES.md), [progress](docs/PROGRESS.md), and the [privacy boundary](SECURITY.md).

## Try the research prototype

The prototype requires Unity 6 and a maintained Python release (3.13 recommended). It uses offline fixtures by default; real account use and AI requests require explicit owner action. An unsigned [standalone development build](docs/release/companion-packaging.md) is also available for prototype evaluation.

1. From this checkout, prepare and start the companion:

   ```sh
   python3 scripts/bootstrap.py
   .venv/bin/python -m game_chat_companion
   ```

   On Windows use `py` and `.venv\Scripts\python.exe`.
2. Open [samples/UnityGameChat](samples/UnityGameChat) in Unity. Use **GameObject → Game Chat → AI Chat Launcher**, press Play, and click **AI Chat**. The [package API guide](Packages/com.ithinker.gamechat/README.md) describes the current prototype integration.
3. Click **Open companion** and review context before enabling sharing. The [provider guides](docs/providers/README.md) describe the prototype's available modes and their limitations.

## Verify locally

```sh
.venv/bin/python scripts/verify.py
.venv/bin/python scripts/verify.py --unity
```

The first command runs offline Python tests and package syntax checks. The second also runs Unity EditMode tests and requires an installed, activated editor. Pass `--unity-editor /absolute/path/to/Unity` or set `UNITY_EDITOR` when automatic macOS discovery is unsuitable. Tests do not log in to a provider or spend AI credits. Results from this machine are recorded in [progress](docs/PROGRESS.md).

## Project information

- [Requirements and research](docs/REQUIREMENTS.md)
- [Execution plan](docs/PLAN.md) and [progress](docs/PROGRESS.md)
- [Development and continuation](docs/DEVELOPMENT.md)
- [Contribution guide](CONTRIBUTING.md) and [security/privacy](SECURITY.md)
- [Asset Store release requirements](docs/release/asset-store.md)
