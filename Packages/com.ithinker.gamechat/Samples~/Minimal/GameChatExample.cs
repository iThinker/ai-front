using System.Collections.Generic;
using IThinker.GameChat;
using UnityEngine;

namespace GameChat.Samples
{
    public sealed class GameChatExample : MonoBehaviour, IGameStateProvider
    {
        [SerializeField] private string currentArea = "Harbor";
        [SerializeField] private string currentObjective = "Find the lighthouse";

        private void Start()
        {
            var launcher = gameObject.AddComponent<GameChatLauncher>();
            launcher.Configure(new GameChatConfiguration
            {
                GameId = "example.harbor-adventure",
                DisplayName = "Harbor Adventure",
                Guidance = "Help the player understand mechanics. Ask before giving story spoilers.",
                Placement = GameChatPlacement.BottomRight,
                Locale = "en"
            }, this);
        }

        public IReadOnlyDictionary<string, string> CaptureSnapshot()
        {
            return new Dictionary<string, string>
            {
                ["area"] = currentArea,
                ["objective"] = currentObjective
            };
        }
    }
}
