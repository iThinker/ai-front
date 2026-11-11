using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GameChat.Cli;
using IThinker.GameChat;
using NUnit.Framework;

namespace IThinker.GameChat.Tests
{
    public sealed class NativeCliProcessTests
    {
        [Test]
        public async Task PrivatePipesPreserveUtf8ArgumentsEnvironmentAndStdinEof()
        {
#if UNITY_EDITOR_OSX
            const string value = "space ' quote \" café 雪";
            var launcher = new NativeCliProcessLauncher();
            using (var process = launcher.Start(new CliProcessStart("/bin/sh", new[] { "-c", "printf '%s\\n' \"$1\" \"$ONLY\" \"${AIFRONT_UNSHARED-unset}\"; i=0; while [ $i -lt 3000 ]; do printf 'output\\n'; printf 'errors\\n' >&2; i=$((i+1)); done; cat", "fixture", value }, "/tmp",
                new Dictionary<string, string> { ["PATH"] = "/usr/bin:/bin", ["ONLY"] = value })))
            using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
            {
                var output = process.StandardOutput.ReadToEndAsync();
                var error = process.StandardError.ReadToEndAsync();
                await process.StandardInput.WriteAsync("fresh context 雪");
                process.StandardInput.Close();
                await process.WaitForExitAsync(deadline.Token);
                Assert.AreEqual(0, process.ExitCode);
                var text = await output;
                Assert.That(text, Does.StartWith(value + "\n" + value + "\nunset\n").And.EndWith("fresh context 雪"));
                Assert.AreEqual(3000 * 7, (await error).Length);
            }
#else
            Assert.Ignore("macOS native process backend");
#endif
        }
        [Test]
        public async Task KillReleasesDescendantPipesAfterTheRootExits()
        {
#if UNITY_EDITOR_OSX
            using (var process = new NativeCliProcessLauncher().Start(new CliProcessStart("/bin/sh", new[] { "-c", "sleep 30 & printf '%s\\n' $!; exit 0" }, "/tmp", new Dictionary<string, string> { ["PATH"] = "/usr/bin:/bin" })))
            using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
            {
                string child = await process.StandardOutput.ReadLineAsync();
                Assert.IsTrue(int.TryParse(child, out _));
                await process.WaitForExitAsync(deadline.Token);
                process.Kill();
                Assert.AreEqual("", await process.StandardOutput.ReadToEndAsync());
            }
#else
            Assert.Ignore("macOS native process backend");
#endif
        }
        [Test]
        public async Task DisposeInterruptsPendingOutputReads()
        {
#if UNITY_EDITOR_OSX
            var process = new NativeCliProcessLauncher().Start(new CliProcessStart("/bin/sh", new[] { "-c", "sleep 30" }, "/tmp", new Dictionary<string, string> { ["PATH"] = "/usr/bin:/bin" }));
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            process.Dispose();
            var readers = Task.WhenAll(output.ContinueWith(_ => { }), error.ContinueWith(_ => { }));
            Assert.AreSame(readers, await Task.WhenAny(readers, Task.Delay(2000)), "Disposed native pipes left blocked readers");
#else
            Assert.Ignore("macOS native process backend");
#endif
        }
        [Test]
        public async Task SetupCommandRunsAQuotedCustomClientPath()
        {
#if UNITY_EDITOR_OSX
            string directory = Path.Combine(Path.GetTempPath(), "AI front café '" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string client = Path.Combine(directory, "client");
            File.WriteAllText(client, "#!/bin/sh\nprintf '%s' \"$1\"\n");
            var launcher = new NativeCliProcessLauncher();
            var environment = new Dictionary<string, string> { ["PATH"] = "/usr/bin:/bin" };
            try
            {
                using (var permissions = launcher.Start(new CliProcessStart("/bin/chmod", new[] { "+x", client }, directory, environment)))
                    await permissions.WaitForExitAsync();
                string command = InGameChatPanel.ExecutableCommand("client login", new[] { "login" }, client, "macOS Terminal", true);
                using (var process = launcher.Start(new CliProcessStart("/bin/sh", new[] { "-c", command }, directory, environment)))
                {
                    process.StandardInput.Close();
                    var output = process.StandardOutput.ReadToEndAsync();
                    var error = process.StandardError.ReadToEndAsync();
                    await process.WaitForExitAsync();
                    Assert.AreEqual(0, process.ExitCode, await error);
                    Assert.AreEqual("login", await output);
                }
                Assert.AreEqual("& 'C:\\AI front\\it''s\\client.exe' 'login'", InGameChatPanel.ExecutableCommand("client login", new[] { "login" }, "C:\\AI front\\it's\\client.exe", "Windows PowerShell", true));
                Assert.AreEqual("client login", InGameChatPanel.ExecutableCommand("client login", new[] { "login" }, client, "macOS Terminal", false));
            }
            finally { Directory.Delete(directory, true); }
#else
            Assert.Ignore("macOS native process backend");
#endif
        }
        [Test]
        public void EmbeddedNulIsRejectedBeforeStartingAProcess()
        {
            var start = new CliProcessStart("/bin/sh", new[] { "bad\0argument" }, "/tmp", new Dictionary<string, string>());
            Assert.Throws<ArgumentException>(() => new NativeCliProcessLauncher().Start(start));
        }
    }
}
