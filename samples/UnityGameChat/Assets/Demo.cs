using System;
using IThinker.GameChat;
using UnityEngine;

public sealed class Demo : MonoBehaviour
{
    private int checkpoint = 1;
    private InGameChatPanel panel;
    private bool supplyingPreview;

    private void Start()
    {
        panel = gameObject.AddComponent<InGameChatPanel>();
        panel.SetSession(new DemoFixture());
        panel.Chat.SnapshotRequested += () => { supplyingPreview = true; try { RefreshState(); } finally { supplyingPreview = false; } };
    }

    private void RefreshState()
    {
        if (panel.Chat.IsOpen && (panel.Chat.Consent || supplyingPreview))
        {
            panel.Chat.Guidance = "Help the player find the lighthouse without spoilers.";
            panel.Chat.ReplaceContext("{\"area\":\"Harbor\",\"checkpoint\":" + checkpoint + "}");
        }
    }

    private void OnGUI()
    {
        GUI.Label(new Rect(20, 20, 400, 30), "Harbor Adventure — checkpoint " + checkpoint);
        if (GUI.Button(new Rect(20, 55, 180, 36), "Advance checkpoint")) { checkpoint++; RefreshState(); }
        GUI.Label(new Rect(20, 100, 420, 45), "Offline fixture only; no provider login or inference.");
    }

    private sealed class DemoFixture : IProviderSession
    {
        public bool IsAvailable => true;
        public string AuthState => "Offline demo fixture";
        public void BeginAuthentication() { }
        public void Send(long id, ProviderRequest request, Action<long, ProviderEventKind, string> onEvent)
        {
            onEvent(id, ProviderEventKind.Delta, "Demo response: ");
            onEvent(id, ProviderEventKind.Completed, "Explore the harbor for a path to the lighthouse.");
        }
        public void Cancel(long id) { }
    }
}
