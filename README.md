# Game Chat

A Unity plugin for player-owned AI assistance, with a separate local chat companion. Production qualification is underway; this build is not yet ready for Asset Store submission. No hosted project backend, developer API key, or paid service is required for offline development.

The game supplies optional guidance and read-only state. Players review and approve context sharing in the companion. Chat messages and provider credentials are absent from the Unity-facing API. See the [privacy boundary](SECURITY.md).

## Features

- One-action Unity launcher setup and runtime configuration.
- Provider chooser with separate adapters and capability-aware behavior.
- Player-approved guidance and game-state sharing.
- Progressive replies, Stop, clear conversation and disconnect.
- Account-specific model discovery and optional OS credential storage for supported integrations.
- Local builds, offline provider/browser tests, demo scene and manual qualification guides.

See the concise [feature status](docs/FEATURES.md), individual [provider guides](docs/providers/README.md), and [test evidence](docs/testing/README.md). Website access, native-host context access and direct integrated chat are documented as different modes.

## Try the preview

1. Install a maintained Python release (3.13 recommended) and Unity 6. The core supports Python 3.9+; optional integrations may require newer Python. This sample uses Unity **6000.6.8f1**. An unsigned [standalone development build](docs/release/companion-packaging.md) can remove the Python prerequisite.
2. From this checkout, prepare the local environment:

   ```sh
   python3 scripts/bootstrap.py
   .venv/bin/python -m game_chat_companion
   ```

   On Windows use `py` and `.venv\Scripts\python.exe`. The default mode offers provider-website access without AI requests. Eligible local/open-source use can opt into the account adapter with `--enable-chatgpt-preview`; signing in and sending messages require your own eligible ChatGPT account. No provider API key should be pasted into Unity.

3. Open [samples/UnityGameChat](samples/UnityGameChat) in Unity. Use **GameObject → Game Chat → AI Chat Launcher**, then press Play and click **AI Chat**. The package's [public API guide](Packages/com.ithinker.gamechat/README.md) describes runtime configuration and state integration.
4. Click **Open companion**. The browser UI is separate from the game. Select a provider; for ChatGPT preview, sign in and select a model returned by the account API. Review context before enabling sharing. Claude's external site receives no automatic context.

For another Unity project, add this Git URL through Package Manager (use a reviewed commit/tag for a release):

```text
https://github.com/iThinker/game_chat_plugin.git?path=/Packages/com.ithinker.gamechat
```

The local companion must already be running for this preview. The one-click Unity integration creates the launcher; it does not yet install or bundle a signed companion.

## Verify locally

```sh
.venv/bin/python scripts/verify.py
.venv/bin/python scripts/verify.py --unity
```

The first command runs offline Python tests and package syntax checks. The second also runs Unity EditMode tests and requires an installed, activated editor. Pass `--unity-editor /absolute/path/to/Unity` or set `UNITY_EDITOR` when automatic macOS discovery is unsuitable. Tests never log in to a provider or spend AI credits. Results from this machine are recorded in [progress](docs/PROGRESS.md).

## Scope and next steps

- [Requirements and official-source research](docs/REQUIREMENTS.md): feasibility of all twelve original requirements.
- [Execution plan](docs/PLAN.md): milestones, public bridge contract, alternatives and release gates.
- [Progress and next task](docs/PROGRESS.md): durable handoff for continued implementation.
- [Development and continuation](docs/DEVELOPMENT.md): local setup, bounded scheduled work and known dependencies.
- [Contribution guide](CONTRIBUTING.md) and [security/privacy](SECURITY.md).

The release target is the **Unity Asset Store**. Its executable-dependency rule currently blocks the companion architecture; provider permissions and final device/account qualification also remain open. The [release acceptance plan](docs/release/asset-store.md) records the required evidence and a ready-to-send Unity architecture question. Publication and licensing remain owner actions.
