using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AIFront.Core;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace IThinker.GameChat.Tests
{
    public sealed class NativeAccountLifecycleTests
    {
        [UnityTest]
        public IEnumerator BrowserDispatchIsMainThreadAndCloseCancelsWithoutExposingAuthorization()
        {
            var service = new Accounts();
            using (var chat = new InGameChat())
            {
                int launches = 0, thread = Thread.CurrentThread.ManagedThreadId;
                chat.OpenBrowser = url => { Assert.AreEqual(thread, Thread.CurrentThread.ManagedThreadId); launches++; };
                chat.Configure(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json"), new[] { service.Descriptor }, service);
                chat.Open();
                for (int i = 0; i < 30 && (string)chat.State["screen"] != "providers"; i++) { chat.Update(); yield return null; }
                chat.Command("select", "account"); chat.Update();
                chat.Command("sign-in");
                Assert.AreEqual(0, launches);
                chat.Update();
                Assert.AreEqual(1, launches);
                Assert.That(chat.State.ToString(), Does.Not.Contain("opaque-secret"));
                chat.Close();
                Assert.IsTrue(service.Cancelled);
                chat.Open();
                for (int i = 0; i < 30 && (string)chat.State["screen"] != "providers"; i++) { chat.Update(); yield return null; }
                chat.Command("select", "account"); chat.Update();
                chat.Command("sign-in");
                chat.Close(); chat.Update();
                Assert.AreEqual(1, launches, "Queued sign-in opened after close");
                chat.Open();
                for (int i = 0; i < 30 && (string)chat.State["screen"] != "providers"; i++) { chat.Update(); yield return null; }
                chat.Command("select", "account"); chat.Update();
                chat.OpenBrowser = _ => throw new InvalidOperationException("Synthetic launch failure");
                chat.Command("sign-in"); chat.Update();
                Assert.IsTrue(service.Cancelled);
                Assert.That(chat.Error, Does.Contain("browser could not open"));
            }
        }
        private sealed class Accounts : IProviderService, IAccountProviderService
        {
            public bool Cancelled;
            public ProviderDescriptor Descriptor => new ProviderDescriptor("account", "Synthetic account", "account", "Synthetic only", Array.Empty<ProviderLink>(), SetupKind: ProviderSetupKind.Account);
            public ProviderPath ResolvePath(string id, string savedPath = null) => new ProviderPath("", ExecutablePathStatus.Unavailable, "Account flow");
            public Task<SetupReadiness> CheckAsync(ProviderConfig config, CancellationToken cancellationToken = default) => Task.FromResult(SetupReadiness.NeedsSetup);
            public IChatSession CreateSession(ProviderConfig config) => throw new InvalidOperationException();
            public Task<IReadOnlyList<ProviderAccount>> ListAccountsAsync(string id, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProviderAccount>>(Array.Empty<ProviderAccount>());
            public Task<AccountSignInAttempt> BeginSignInAsync(string id, string accountId = null, CancellationToken cancellationToken = default)
            {
                Cancelled = false;
                var completion = new TaskCompletionSource<ProviderSetupResult>();
                return Task.FromResult(new AccountSignInAttempt("https://example.invalid/?id_token_hint=opaque-secret", completion.Task, () => { Cancelled = true; completion.TrySetCanceled(); }));
            }
            public Task<ProviderDisconnectResult> DisconnectAsync(string id, string accountId = null, CancellationToken cancellationToken = default) => Task.FromResult(new ProviderDisconnectResult());
        }
    }
}
