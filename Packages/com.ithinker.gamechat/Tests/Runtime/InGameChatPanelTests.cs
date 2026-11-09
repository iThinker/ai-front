using System;
using System.Collections;
using IThinker.GameChat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class InGameChatPanelTests
{
    [UnityTest]
    public IEnumerator PanelRefreshesContextAndCancelsOnDisable()
    {
        var gameObject = new GameObject("Offline panel test");
        var panel = gameObject.AddComponent<InGameChatPanel>();
        var fixture = new Fixture();
        panel.SetSession(fixture);
        string state = "{\"score\":1}";
        panel.Chat.SnapshotRequested += () => panel.Chat.ReplaceContext(state);
        panel.Open();
        panel.Chat.SetConsent(true);
        state = "{\"score\":2}";
        Assert.IsTrue(panel.Chat.Send("hello"));
        Assert.AreEqual(state, fixture.Request.ContextJson);
        fixture.Emit(ProviderEventKind.Delta, "part");
        fixture.Emit(ProviderEventKind.Completed, "done");
        yield return null;
        Assert.IsFalse(panel.Chat.IsSending);
        Assert.IsTrue(panel.Chat.Send("again"));
        gameObject.SetActive(false);
        Assert.AreEqual(1, fixture.CancelCount);
        fixture.Emit(ProviderEventKind.Completed, "late");
        gameObject.SetActive(true);
        yield return null;
        Assert.IsFalse(panel.Chat.IsOpen);
        Assert.IsFalse(panel.Chat.IsSending);
        UnityEngine.Object.Destroy(gameObject);
        yield return null;
    }

    private sealed class Fixture : IProviderSession
    {
        public bool IsAvailable => true;
        public string AuthState => "offline fixture";
        public ProviderRequest Request;
        public int CancelCount;
        private long id;
        private Action<long, ProviderEventKind, string> callback;
        public void BeginAuthentication() { }
        public void Send(long requestId, ProviderRequest request, Action<long, ProviderEventKind, string> onEvent)
        { id = requestId; Request = request; callback = onEvent; }
        public void Cancel(long requestId) { CancelCount++; }
        public void Emit(ProviderEventKind kind, string text) => callback(id, kind, text);
    }
}
