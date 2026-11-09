using UnityEngine;

namespace IThinker.GameChat
{
    public sealed class InGameChatPanel : MonoBehaviour
    {
        private readonly InGameChat chat = new InGameChat();
        private string input = "";
        private Vector2 scroll;
        public InGameChat Chat => chat;

        public void SetSession(IProviderSession session) => chat.SetSession(session);
        public void Open() => chat.Open();
        private void Update() { chat.Update(); }
        private void OnDisable() { chat.Close(); }
        private void OnDestroy() { chat.Dispose(); }
        private void OnGUI()
        {
            if (!chat.IsOpen)
            {
                if (GUI.Button(new Rect(Screen.width - 150, 20, 130, 36), "Open chat")) Open();
                return;
            }
            float width = Mathf.Min(440, Screen.width - 20);
            float height = Mathf.Min(500, Screen.height - 20);
            GUILayout.BeginArea(new Rect(Screen.width - width - 10, 10, width, height), GUI.skin.box);
            GUILayout.BeginHorizontal(); GUILayout.Label("Game chat");
            if (GUILayout.Button("Close", GUILayout.Width(65))) chat.Close();
            GUILayout.EndHorizontal();
            GUILayout.Label("Provider: " + chat.AuthState + " — " + chat.Status);
            if (chat.AuthState == "signed_out" && GUILayout.Button("Sign in")) chat.BeginAuthentication();
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
            GUILayout.Label("Context fields and types: " + (chat.ContextScope ?? "none"));
            if (!string.IsNullOrEmpty(chat.Guidance)) GUILayout.Label("Game guidance: " + chat.Guidance);
            GUILayout.Label(chat.Transcript); GUILayout.EndScrollView();
            if (!chat.Consent && GUILayout.Button("Review context")) chat.ReviewPreview();
            bool consent = GUILayout.Toggle(chat.Consent, "Share game context and guidance with the provider");
            if (consent != chat.Consent) chat.SetConsent(consent);
            input = GUILayout.TextField(input, 8192);
            GUILayout.BeginHorizontal();
            GUI.enabled = chat.CanSend;
            if (GUILayout.Button("Send") && chat.Send(input)) input = "";
            GUI.enabled = chat.IsSending;
            if (GUILayout.Button("Stop")) chat.Stop();
            GUI.enabled = true;
            if (GUILayout.Button("Clear")) chat.Clear();
            GUILayout.EndHorizontal(); GUILayout.EndArea();
        }

    }
}
