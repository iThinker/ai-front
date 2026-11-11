using System;
using System.IO;
using System.Threading.Tasks;
using IThinker.GameChat;
using NUnit.Framework;

namespace IThinker.GameChat.Tests
{
    public sealed class InGameChatTests
    {
        [Test]
        public void NativeControllerShowsQualifiedProvidersWithoutCapturingWhileClosed()
        {
            using (var chat = new InGameChat())
            {
                int captures = 0;
                chat.CaptureContext = () => { captures++; return new AiFrontContext("{}"); };
                chat.Configure(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json"));
                Assert.IsTrue(chat.IsReady);
                Assert.That(chat.State["providers"].ToString(), Does.Contain("codex").And.Contain("copilot").And.Not.Contain("antigravity"));
                chat.Update();
                Assert.AreEqual(0, captures);
                chat.Close();
                Assert.IsFalse(chat.IsOpen);
            }
        }
    }
}
