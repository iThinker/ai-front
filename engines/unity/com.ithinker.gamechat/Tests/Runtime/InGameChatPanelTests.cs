using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AIFront.Core;
using IThinker.GameChat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public sealed class InGameChatPanelTests
{
    [UnityTest]
    public IEnumerator NativeFlowCapturesFreshContextPreservesDraftAndCancelsOnDisable()
    {
        var item = new GameObject("Offline AI-front test");
        var panel = item.AddComponent<InGameChatPanel>();
        var provider = new Fixture();
        int score = 1, captures = 0;
        string settings = Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json");
        panel.Configure("test", () => { captures++; return new AiFrontContext("{\"score\":" + score + "}"); },
            new[] { new ProviderDescriptor("fixture", "Offline native test provider", "fixture", "Simulated setup", Array.Empty<ProviderLink>()) }, provider, settings);
        var root = item.GetComponent<UIDocument>().rootVisualElement;
        Click(root.Q<Button>("open"));
        yield return Until(() => (string)panel.Chat.State["screen"] == "providers");
        Click(root.Q<Button>("provider-fixture"));
        yield return null;
        Click(root.Q<Button>("confirm"));
        yield return Until(() => (string)panel.Chat.State["screen"] == "chat");
        Assert.Greater(captures, 0);
        score = 2;
        root.Q<TextField>("composer").value = "hello";
        Click(root.Q<Button>("send"));
        yield return Until(() => provider.Request != null);
        Assert.AreEqual("{\"score\":2}", provider.Request.Context.Json);
        provider.Complete("{\"response\":\"**Native reply**\"}");
        yield return Until(() => !(bool)panel.Chat.State["isWaiting"]);
        Assert.AreEqual("Native reply", (string)panel.Chat.State["messages"].Last["plainText"]);
        root.Q<TextField>("composer").value = "preserved draft";
        Click(root.Q<Button>("settings"));
        yield return null;
        Assert.IsNull(root.Q<TextField>("composer"));
        Click(root.Q<Button>("back"));
        yield return null;
        Assert.AreEqual("preserved draft", root.Q<TextField>("composer").value);
        Click(root.Q<Button>("send"));
        yield return Until(() => (bool)panel.Chat.State["isWaiting"]);
        item.SetActive(false);
        Assert.IsFalse(item.GetComponent<UIDocument>().enabled);
        Assert.Greater(provider.Cancels, 0);
        provider.Complete("late callback");
        item.SetActive(true);
        yield return null;
        Assert.IsFalse(panel.Chat.IsOpen);
        Assert.IsTrue(item.GetComponent<UIDocument>().enabled);
        Assert.That(panel.Chat.State["messages"].ToString(), Does.Not.Contain("late callback"));
        UnityEngine.Object.Destroy(item);
        if (File.Exists(settings)) File.Delete(settings);
        yield return null;
    }
    private static void Click(Button button)
    {
        Assert.IsNotNull(button);
        using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); }
    }
    private static IEnumerator Until(Func<bool> condition)
    {
        float deadline = Time.realtimeSinceStartup + 10;
        while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(condition(), "Native flow timed out");
    }
    private sealed class Fixture : IProviderService, IChatSession
    {
        public ChatRequest Request;
        public int Cancels;
        private Action<ChatEvent> callback;
        private string requestId;
        private TaskCompletionSource<bool> completion;
        public ProviderPath ResolvePath(string id, string saved = null) => new ProviderPath("fixture", ExecutablePathStatus.Found, "Offline fixture");
        public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(SetupReadiness.Ready);
        public IChatSession CreateSession(ProviderConfig config) => this;
        public Task SendAsync(string id, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken cancellationToken = default)
        {
            requestId = id; Request = request; callback = onEvent;
            completion = new TaskCompletionSource<bool>();
            cancellationToken.Register(() => completion.TrySetCanceled());
            return completion.Task;
        }
        public void Cancel(string id) { Cancels++; completion?.TrySetCanceled(); }
        public void Complete(string text) { callback?.Invoke(new ChatEvent(requestId, "completed", text)); completion?.TrySetResult(true); }
    }
}
