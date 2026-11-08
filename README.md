# Game Chat

A Unity plugin for player-owned AI assistance, with a separate local chat companion. **Desktop development preview:** ChatGPT account integration is opt-in and subject to provider eligibility; Claude currently opens its official website. No hosted project backend, developer API key, or paid service is required for offline development.

The game supplies optional guidance and read-only state. Players review and approve context sharing in the companion. Chat messages and provider credentials are absent from the Unity-facing API. See the [privacy boundary and limitations](SECURITY.md) before distributing a game.

## Try the preview

1. Install Python 3.9+ and Unity 6. This sample uses Unity **6000.6.8f1**.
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

The preview has no production security guarantee, native in-game overlay, persistent credential vault, full translation set, MCP execution, or qualified mobile/Web/console support. ChatGPT eligibility for commercial game distribution and a supported personal-account Claude integration remain external release gates. No open-source distribution license has been selected yet.
