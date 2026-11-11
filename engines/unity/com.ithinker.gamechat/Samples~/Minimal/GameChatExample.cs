using IThinker.GameChat;
using Newtonsoft.Json;
using UnityEngine;

namespace GameChat.Samples
{
    public sealed class GameChatExample : MonoBehaviour
    {
        [SerializeField] private string currentArea = "Harbor";
        [SerializeField] private string currentObjective = "Find the lighthouse";

        private void Start()
        {
            var panel = gameObject.AddComponent<InGameChatPanel>();
            panel.Configure("example.harbor-adventure", () => new AiFrontContext(
                JsonConvert.SerializeObject(new { area = currentArea, objective = currentObjective }),
                "Help the player understand mechanics. Avoid story spoilers."));
        }
    }
}
