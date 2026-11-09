using System.Collections.Generic;
using IThinker.GameChat;
using UnityEngine;

public sealed class Demo : MonoBehaviour, IGameStateProvider
{
    private int checkpoint = 1;
    private GameChatLauncher launcher;

    private void Start()
    {
        launcher = gameObject.AddComponent<GameChatLauncher>();
        launcher.Configure(new GameChatConfiguration
        {
            GameId = "example.harbor-adventure",
            DisplayName = "Harbor Adventure",
            Guidance = "Help the player find the lighthouse without spoiling the story.",
            AllowedProviders = new[] { GameChatProvider.ChatGpt, GameChatProvider.Claude, GameChatProvider.Gemini, GameChatProvider.Grok, GameChatProvider.DeepSeek }
        }, this);
    }

    public IReadOnlyDictionary<string, string> CaptureSnapshot() => new Dictionary<string, string>
    {
        ["area"] = "Harbor",
        ["checkpoint"] = checkpoint.ToString()
    };

    private void OnGUI()
    {
        GUI.Label(new Rect(20, 20, 400, 30), "Harbor Adventure — checkpoint " + checkpoint);
        if (GUI.Button(new Rect(20, 55, 180, 36), "Advance checkpoint"))
        {
            checkpoint++;
            launcher.RefreshState();
        }
        GUI.Label(new Rect(20, 100, 480, 50), "Use AI Chat to choose a provider. State is shared only with consent.");
    }
}
