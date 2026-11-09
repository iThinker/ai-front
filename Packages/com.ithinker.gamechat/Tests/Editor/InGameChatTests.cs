using System;
using System.Threading;
using IThinker.GameChat;
using NUnit.Framework;

namespace IThinker.GameChat.Tests
{
    public sealed class InGameChatTests
    {
        [Test]
        public void ConsentControlsCaptureAndMissingRefreshAborts()
        {
            var chat = new InGameChat(); var provider = new Fixture(); int captures = 0; bool supply = true;
            chat.SetSession(provider);
            chat.SnapshotRequested += () => { captures++; if (supply) { chat.Guidance = "help"; chat.ReplaceContext("{\"score\":1}"); } };
            chat.Open(); Assert.AreEqual(1, captures);
            Assert.IsTrue(chat.Send("without consent")); Assert.AreEqual(1, captures);
            Assert.IsNull(provider.Request.ContextJson); provider.Emit(ProviderEventKind.Completed, "ok");
            chat.SetConsent(true); Assert.IsTrue(chat.Send("with consent"));
            Assert.AreEqual("help", provider.Request.Guidance); provider.Emit(ProviderEventKind.Completed, "ok");
            supply = false; Assert.IsFalse(chat.Send("must not send"));
            Assert.IsFalse(chat.Consent); Assert.AreEqual(2, provider.Sends);
            chat.SetConsent(false); Assert.IsTrue(chat.Send("without context")); Assert.AreEqual(3, captures);
        }

        [Test]
        public void JsonScopeValidationAndChangedScopeAbort()
        {
            var chat = new InGameChat(); var provider = new Fixture(); string snapshot = "{\"score\":1}";
            chat.SetSession(provider); chat.SnapshotRequested += () => chat.ReplaceContext(snapshot);
            chat.Open(); chat.SetConsent(true); chat.Send("one");
            Assert.IsFalse(chat.ReplaceContext("{\"a\":1,\"\\u0061\":2}"));
            Assert.AreEqual(1, provider.Cancels); provider.Emit(ProviderEventKind.Delta, "late");
            Assert.That(chat.Transcript, Does.Not.Contain("late"));
            snapshot = "{\"a\":\"" + new string('x', 16384) + "\"}"; chat.ReviewPreview(); Assert.IsFalse(chat.Consent);
            snapshot = "[" + new string('[', 9) + new string(']', 9) + "]"; chat.ReviewPreview(); chat.SetConsent(true); Assert.IsFalse(chat.Consent);
            snapshot = "{\"score\":1}"; chat.ReviewPreview(); chat.SetConsent(true);
            snapshot = "{\"score\":\"one\"}"; Assert.IsFalse(chat.Send("two")); Assert.AreEqual(1, provider.Sends);
        }

        [Test]
        public void ValueRefreshKeepsPendingReplyAndNextRequestUsesNewValue()
        {
            var chat = new InGameChat(); var provider = new Fixture(); string snapshot = "{\"score\":1}";
            chat.SetSession(provider); chat.SnapshotRequested += () => chat.ReplaceContext(snapshot);
            chat.Open(); chat.SetConsent(true); chat.Send("one"); var original = provider.Request;
            snapshot = "{\"score\":2}"; Assert.IsTrue(chat.ReplaceContext(snapshot));
            Assert.AreEqual(0, provider.Cancels); Assert.IsTrue(chat.IsSending);
            Assert.Less(original.ContextRevision, chat.ContextRevision);
            provider.Emit(ProviderEventKind.Completed, "finished"); Assert.That(chat.Transcript, Does.Contain("finished"));
            Assert.IsTrue(chat.Send("two")); Assert.AreEqual(snapshot, provider.Request.ContextJson);
        }

        [Test]
        public void TimeoutOverflowReentrancyAndBackgroundEventsAreSafe()
        {
            var chat = new InGameChat(); var provider = new Fixture(); chat.SetSession(provider); chat.Open();
            chat.Changed += () => { if (chat.IsSending) chat.Close(); };
            Assert.IsFalse(chat.Send("stop")); Assert.AreEqual(0, provider.Sends);
            chat = new InGameChat(); provider = new Fixture(); chat.SetSession(provider); chat.Open();
            chat.TimeoutTicks = 0; chat.Send("timeout"); chat.Update(); Assert.IsFalse(chat.IsSending); Assert.AreEqual(1, provider.Cancels);
            chat.TimeoutTicks = long.MaxValue / 2; chat.Send("overflow"); provider.Emit(ProviderEventKind.Delta, new string('x', 70000));
            Assert.IsFalse(chat.IsSending); Assert.AreEqual(2, provider.Cancels);
            chat.Send("async"); var thread = new Thread(() => provider.Emit(ProviderEventKind.Completed, "done")); thread.Start(); thread.Join();
            Assert.IsTrue(chat.IsSending); chat.Update(); Assert.IsFalse(chat.IsSending);
        }

        [Test]
        public void StaleBackgroundOverflowCannotCancelNewRequest()
        {
            var chat = new InGameChat(); var provider = new Fixture(); chat.SetSession(provider); chat.Open();
            chat.Send("old"); var old = provider.SnapshotEmitter(); chat.Stop();
            chat.Send("new");
            var thread = new Thread(() => old(ProviderEventKind.Delta, new string('x', 70000)));
            thread.Start(); thread.Join(); chat.Update(); Assert.IsTrue(chat.IsSending);
            provider.Emit(ProviderEventKind.Completed, "ok"); Assert.IsFalse(chat.IsSending);
        }

        private sealed class Fixture : IProviderSession
        {
            public bool IsAvailable => true; public string AuthState => "fixture";
            public ProviderRequest Request; public int Cancels, Sends;
            private long id; private Action<long, ProviderEventKind, string> callback;
            public void BeginAuthentication() { }
            public void Send(long requestId, ProviderRequest request, Action<long, ProviderEventKind, string> onEvent)
            { id = requestId; Request = request; callback = onEvent; Sends++; }
            public void Cancel(long requestId) { Cancels++; }
            public void Emit(ProviderEventKind kind, string text) => callback(id, kind, text);
            public Action<ProviderEventKind, string> SnapshotEmitter()
            { var capturedId = id; var capturedCallback = callback; return (kind, text) => capturedCallback(capturedId, kind, text); }
        }
    }
}
