using GameChat.Cli;
using System.Text;

if (args.Length == 1)
{
    var result = await CodexCompatibility.CheckAsync(Path.GetFullPath(args[0]));
    Console.WriteLine($"Installed={result.Installed}; Version={result.Version}; Status={result.Status}");
    return;
}
if (OperatingSystem.IsWindows()) { Console.WriteLine("Fake process tests require a POSIX shell."); return; }
var dir = Path.Combine(Path.GetTempPath(), "game-chat-test-" + Guid.NewGuid());
Directory.CreateDirectory(dir);
var script = Path.Combine(dir, "fake cli");
const string preflight = "if [ \"$1\" = --version ]; then echo '2.1.319 (Claude Code)'; exit; fi\nif [ \"$1\" = --help ]; then echo '--restricted --safe-mode --tools --disallowedTools --strict-mcp-config --mcp-config --permission-prompts --no-chrome --no-session-persistence --include-partial-messages'; exit; fi\n";
try
{
    async Task<List<ChatEvent>> Run(string body, string message = "hello")
    {
        await File.WriteAllTextAsync(script, "#!/bin/sh\n" + preflight + body);
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var events = new List<ChatEvent>();
        await new ClaudeCodeSession(script, true).SendAsync("1", new(message, 1, "{\"hp\":1}"), events.Add);
        return events;
    }
    void Assert(bool value, string label) { if (!value) throw new Exception(label); }
    await File.WriteAllTextAsync(script, "#!/bin/sh\nif [ \"$1\" = auth ]; then touch \"$0.auth\"; fi\nif [ \"$1\" = --version ]; then echo 2.1.319; else echo --restricted; fi\n");
    File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    var capability = await new ClaudeCodeSession(script, true).CheckAsync();
    Assert(capability.Installed && capability.Status == "unsupported_cli", "missing flags");
    var unsupportedReadiness = await ClaudeReadinessCheck.CheckAsync(script);
    Assert(unsupportedReadiness.Capability.Status == "unsupported_cli" && unsupportedReadiness.LoggedIn == null && !File.Exists(script + ".auth"), "unsupported CLI does not check authentication");
    var rejected = new List<ChatEvent>();
    await new ClaudeCodeSession(script, true).SendAsync("unsupported", new ChatRequest("hello", 1), rejected.Add);
    Assert(rejected.Single().Text == "Installed CLI lacks required controls.", "unsupported preflight blocks request");
    await File.WriteAllTextAsync(script, "#!/bin/sh\nif [ \"$1\" = --version ]; then echo 2.1.319; else head -c 300000 /dev/zero | tr '\\0' a; fi\n");
    capability = await new ClaudeCodeSession(script).CheckAsync();
    Assert(!capability.Installed && capability.Status == "unavailable", "oversized help");
    await File.WriteAllTextAsync(script, "#!/bin/sh\necho secret-account-data >&2\nsleep 20\n");
    using (var preflightDeadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(150)))
    {
        capability = await new ClaudeCodeSession(script).CheckAsync(preflightDeadline.Token);
        Assert(!capability.Installed && capability.Status == "unavailable" && !capability.Version.Contains("secret"), "preflight deadline and redaction");
    }
    await File.WriteAllTextAsync(script, "#!/bin/sh\n[ \"$1\" = --version ] || exit 7\necho 'codex-cli 0.163.0'\necho secret >&2\n");
    capability = await CodexCompatibility.CheckAsync(script);
    Assert(capability.Installed && capability.Version == "0.163.0" && capability.Status == "unverified_tool_isolation", "Codex diagnostic recognizes version only");
    await File.WriteAllTextAsync(script, "#!/bin/sh\necho '2.1.319 (Claude Code)'\n");
    capability = await CodexCompatibility.CheckAsync(script);
    Assert(!capability.Installed && capability.Status == "unavailable", "Codex diagnostic rejects other clients");
    const string codexPreflight = "if [ \"$1\" = --version ]; then echo 'codex-cli 0.167.0'; exit; fi\nif [ \"$1 $2\" = 'exec --help' ]; then echo '--json --ephemeral --ignore-user-config --skip-git-repo-check --sandbox --disable'; exit; fi\nif [ \"$1 $2\" = 'login status' ]; then echo 'Logged in using ChatGPT' >&2; exit; fi\n";
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + codexPreflight.Replace("--json --ephemeral", "--json-extra --ephemeral"));
    Assert((await new CodexSession(script).CheckAsync()).Status == "unsupported_cli", "Codex capability matches whole flags");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + codexPreflight + "[ -z \"$OPENAI_API_KEY\" ] || exit 8\ncase \"$*\" in *--ignore-user-config*--sandbox*read-only*forced_login_method*--disable*shell_tool*) ;; *) exit 9;; esac\npayload=$(cat)\ncase \"$payload\" in *earlier*hp*) ;; *hp*earlier*) ;; *) exit 7;; esac\nprintf '%s\\n' '{\"type\":\"thread.started\"}' '{\"type\":\"turn.started\"}' '{\"type\":\"item.completed\",\"item\":{\"type\":\"agent_message\",\"text\":\"hello\"}}' '{\"type\":\"turn.completed\"}'\n");
    Environment.SetEnvironmentVariable("OPENAI_API_KEY", "secret");
    var codexReadiness = await CodexReadinessCheck.CheckAsync(script);
    Assert(codexReadiness.AuthMode == "chatgpt" && codexReadiness.Capability.Status == "experimental_unverified", "Codex readiness");
    var codexEvents = new List<ChatEvent>();
    await new CodexSession(script, true).SendAsync("codex", new("next", 1, "{\"hp\":1}", History: new[] { new ChatTurn("earlier", "answer") }), codexEvents.Add);
    Assert(codexEvents.Count == 1 && codexEvents[0].Kind == "completed" && codexEvents[0].Text == "hello", "Codex request and output");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + codexPreflight.Replace("Logged in using ChatGPT", "Logged in using an API key") + "touch \"$0.sent\"\n");
    codexEvents.Clear(); await new CodexSession(script, true).SendAsync("codex", new("next", 1), codexEvents.Add);
    Assert(codexEvents.Single().Kind == "error" && !File.Exists(script + ".sent"), "Codex rejects API key login");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + codexPreflight + "cat >/dev/null\nprintf '%s\\n' '{\"type\":\"thread.started\"}' '{\"type\":\"turn.started\"}' '{\"type\":\"item.started\",\"item\":{\"type\":\"command_execution\"}}'\n");
    codexEvents.Clear(); await new CodexSession(script, true).SendAsync("codex", new("next", 1), codexEvents.Add);
    Assert(codexEvents.Single().Kind == "error", "Codex rejects tool events");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + codexPreflight + "cat >/dev/null\nprintf '%s\\n' '{\"type\":\"thread.started\"}' '{\"type\":\"turn.started\"}' '{\"type\":\"turn.completed\"}' '{\"type\":\"item.completed\",\"item\":{\"type\":\"agent_message\",\"text\":\"late\"}}'\n");
    codexEvents.Clear(); await new CodexSession(script, true).SendAsync("codex", new("next", 1), codexEvents.Add);
    Assert(codexEvents.Single().Kind == "error", "Codex rejects events after completion");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + codexPreflight + "cat >/dev/null\nsleep 20\n");
    codexEvents.Clear(); var codexSession = new CodexSession(script, true);
    var codexPending = codexSession.SendAsync("cancel-codex", new("next", 1), codexEvents.Add);
    await Task.Delay(100); codexSession.Cancel("cancel-codex"); await codexPending.WaitAsync(TimeSpan.FromSeconds(3));
    Assert(codexEvents.Single().Kind == "cancelled", "Codex cancellation kills process");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + preflight + "if [ \"$1 $2 $3\" = 'auth status --help' ]; then echo --json; exit; fi\n[ -z \"$ANTHROPIC_API_KEY\" ] || exit 9\necho '{\"loggedIn\":true,\"authMethod\":\"claude.ai\",\"email\":\"private\"}'\n");
    Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", "secret");
    var readiness = await ClaudeReadinessCheck.CheckAsync(script);
    Assert(readiness.LoggedIn == true && readiness.AuthMode == "claude.ai", "readiness uses sanitized environment and whitelisted fields");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + preflight + "if [ \"$3\" = --help ]; then echo --json; exit; fi\necho '{\"loggedIn\":false,\"authMethod\":\"private\"}'\nexit 1\n");
    readiness = await ClaudeReadinessCheck.CheckAsync(script);
    Assert(readiness.LoggedIn == false && readiness.AuthMode == "unknown", "readiness accepts logged out status and redacts unknown mode");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + preflight + "if [ \"$3\" = --help ]; then echo --json; exit; fi\necho '{invalid'\necho secret >&2\n");
    readiness = await ClaudeReadinessCheck.CheckAsync(script);
    Assert(readiness.LoggedIn == null && readiness.AuthMode == "unknown", "malformed auth status fails closed");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + preflight + "if [ \"$3\" = --help ]; then echo --json; exit; fi\nsleep 20\n");
    using (var readinessDeadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(150)))
    {
        readiness = await ClaudeReadinessCheck.CheckAsync(script, readinessDeadline.Token);
        Assert(readiness.LoggedIn == null && readiness.AuthMode == "unknown", "auth status respects deadline");
    }
    var ok = await Run("cat >/dev/null\nprintf '%s' '{\"type\":\"stream_'; sleep .05; printf '%s\\n' 'event\",\"event\":{\"delta\":{\"type\":\"text_delta\",\"text\":\"hi\"}}}'\nprintf '%s\\n' '{\"type\":\"result\",\"subtype\":\"success\",\"is_error\":false}'\n");
    Assert(ok.Count == 2 && ok[0].Text == "hi" && ok[1].Kind == "completed", "fragmented stream");
    var invalid = new List<ChatEvent>();
    await new ClaudeCodeSession(script, true).SendAsync("invalid", new ChatRequest("hello", 1, "{\"x\":1,\"\\u0078\":2}"), invalid.Add);
    Assert(invalid.Single().Kind == "error", "direct request rejects decoded duplicate keys");
    var preCancelled = new List<ChatEvent>();
    using (var cancelledToken = new CancellationTokenSource())
    {
        cancelledToken.Cancel();
        await new ClaudeCodeSession(script, true).SendAsync("pre", new ChatRequest("hello", 1), preCancelled.Add, cancelledToken.Token);
    }
    Assert(preCancelled.Single().Kind == "cancelled", "pre-cancelled request");
    var fail = await Run("cat >/dev/null\necho secret-stderr >&2\nprintf '%s\\n' '{\"type\":\"result\",\"subtype\":\"error_during_execution\",\"is_error\":true}'\n");
    Assert(fail.Count == 1 && fail[0].Kind == "error" && !fail[0].Text.Contains("secret"), "failed terminal and stderr");
    var tool = await Run("cat >/dev/null\nprintf '%s\\n' '{\"type\":\"stream_event\",\"event\":{\"content_block\":{\"type\":\"tool_use\"}}}'\n");
    Assert(tool.Single().Kind == "error", "tool request");
    Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", "secret");
    var injection = await Run("case \"$*\" in *INJECT*|*--bare*) exit 5;; esac\n[ -z \"$ANTHROPIC_API_KEY\" ] || exit 6\ncat >/dev/null\nprintf '%s\\n' '{\"type\":\"result\",\"subtype\":\"success\"}'\n", "INJECT;$(touch /tmp/not-created)");
    Assert(injection.Single().Kind == "completed", "argv and environment");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + preflight + "payload=$(cat)\ncase \"$payload\" in *'\"history\":[{\"user\":\"earlier\",\"assistant\":\"answer\"}]'*) ;; *) exit 9;; esac\nprintf '%s\\n' '{\"type\":\"result\",\"subtype\":\"success\"}'\n");
    File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    var historical = new List<ChatEvent>();
    await new ClaudeCodeSession(script, true).SendAsync("history", new ChatRequest("next", 2, null, null, new[] { new ChatTurn("earlier", "answer") }), historical.Add);
    Assert(historical.Single().Kind == "completed", "structured history on stdin");
    var rejectedHistory = new List<ChatEvent>();
    await new ClaudeCodeSession(script, true).SendAsync("oversized", new ChatRequest("next", 0, History: new[] { new ChatTurn(new string('\"', 12000), "") }), rejectedHistory.Add);
    Assert(rejectedHistory.Single().Kind == "error", "serialized history bound");
    rejectedHistory.Clear();
    await new ClaudeCodeSession(script, true).SendAsync("many", new ChatRequest("next", 0, History: Enumerable.Repeat(new ChatTurn("a", "b"), 21).ToArray()), rejectedHistory.Add);
    Assert(rejectedHistory.Single().Kind == "error", "history turn count bound");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + preflight + "cat >/dev/null\nsleep 20\nprintf '%s\\n' '{\"type\":\"result\",\"subtype\":\"success\"}'\n");
    File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    var session = new ClaudeCodeSession(script, true); var cancelled = new List<ChatEvent>();
    var pending = session.SendAsync("cancel", new("hello", 1), cancelled.Add);
    await Task.Delay(100); session.Cancel("cancel"); await pending.WaitAsync(TimeSpan.FromSeconds(3));
    Assert(cancelled.Count == 1 && cancelled[0].Kind == "cancelled", "cancel kills hanging process");
    await File.WriteAllTextAsync(script, "#!/bin/sh\n" + preflight + "cat >/dev/null\nsleep 20 &\necho $! > \"$0.child\"\nwait\n");
    var descendantEvents = new List<ChatEvent>();
    var descendantSession = new ClaudeCodeSession(script, true);
    var descendantPending = descendantSession.SendAsync("descendant", new("hello", 1), descendantEvents.Add);
    var descendantMarker = script + ".child";
    var descendantDeadline = System.Diagnostics.Stopwatch.StartNew();
    while (!File.Exists(descendantMarker) && descendantDeadline.Elapsed < TimeSpan.FromSeconds(3)) await Task.Delay(10);
    Assert(File.Exists(descendantMarker), "fixture descendant started");
    using (var descendant = System.Diagnostics.Process.GetProcessById(int.Parse(await File.ReadAllTextAsync(descendantMarker))))
    {
        descendantSession.Cancel("descendant");
        await descendantPending.WaitAsync(TimeSpan.FromSeconds(3));
        await descendant.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3));
        Assert(descendant.HasExited && descendantEvents.Single().Kind == "cancelled", "cancel terminates owned descendants");
    }
    var captureCount = 0;
    var json = "{\"hp\":1}";
    var fake = new DeferredSession();
    var controller = new ShowcaseController(fake, () => { captureCount++; return new ContextSnapshot(json, "game guidance"); });
    controller.Open(); controller.Preview(); Assert(controller.Approve(), "approve");
    json = "{\"hp\":2}";
    Assert(controller.Send("one") && captureCount == 2, "consented refresh");
    await fake.Ready.Task.WaitAsync(TimeSpan.FromSeconds(3));
    Assert(fake.Request!.ContextJson == json, "context sent");
    var seen = new List<ChatEvent>();
    fake.Emit("delta", "hello"); fake.Emit("completed", "!");
    Assert(controller.Transcript == "one\n", "queued until drain");
    controller.Drain(seen.Add);
    Assert(controller.Transcript == "one\nhello!" && !controller.IsBusy, "drain terminal");
    json = "{\"hp\":2,\"new\":true}";
    Assert(!controller.Send("two") && !controller.HasConsent, "scope change revokes");
    var captures = captureCount;
    fake.Ready = new();
    Assert(controller.Send("without context") && captureCount == captures, "revoked capture stops");
    await fake.Ready.Task.WaitAsync(TimeSpan.FromSeconds(3));
    Assert(fake.Request!.ContextJson == null, "no context sent");
    Assert(fake.Request.History is { Count: 1 } && fake.Request.History[0] == new ChatTurn("one", "hello!"), "prior completed turn carried forward");
    controller.Stop(); fake.Emit("delta", "stale"); controller.Drain(seen.Add);
    Assert(!controller.Transcript.Contains("stale"), "stale output suppressed");
    fake.Ready = new(); Assert(controller.Send("fail"), "start failed turn");
    await fake.Ready.Task.WaitAsync(TimeSpan.FromSeconds(3));
    fake.Emit("delta", "partial"); fake.Emit("error", "failure"); controller.Drain(seen.Add);
    fake.Ready = new(); Assert(controller.Send("next"), "send after failure");
    await fake.Ready.Task.WaitAsync(TimeSpan.FromSeconds(3));
    Assert(fake.Request!.History is { Count: 1 } && fake.Request.History[0].User == "one", "failed and stopped turns excluded");
    controller.Clear();
    fake.Ready = new(); Assert(controller.Send("after clear"), "send after clear");
    await fake.Ready.Task.WaitAsync(TimeSpan.FromSeconds(3));
    Assert(fake.Request!.History is { Count: 0 }, "clear removes history");
    controller.Close(); Assert(!controller.IsOpen && !controller.HasConsent, "close clears consent");

    controller.Open(); json = "{\"hp\":1,\"\\u0068p\":2}";
    try { controller.Preview(); throw new Exception("duplicate accepted"); }
    catch (InvalidOperationException) { }
    json = "{\"a\":{\"b\":{\"c\":{\"d\":{\"e\":{\"f\":{\"g\":{\"h\":{\"i\":1}}}}}}}}}";
    try { controller.Preview(); throw new Exception("depth accepted"); }
    catch (InvalidOperationException) { }
    json = "{\"hp\":1}"; controller.Preview(); controller.Approve();
    fake.Ready = new(); Assert(controller.Send("hold"), "start response");
    await fake.Ready.Task.WaitAsync(TimeSpan.FromSeconds(3));
    json = "{\"hp\":5}"; controller.Preview();
    Assert(controller.HasConsent && controller.IsBusy, "value-only preview retains active response");
    fake.Emit("delta", new string('x', 65537));
    Assert(fake.Cancels > 0, "overflow cancels session");
    controller.Drain(seen.Add);
    Assert(!controller.IsBusy && controller.LastError == "Response limit exceeded.", "overflow terminal");
    Console.WriteLine("All fake CLI and controller checks passed.");
}
finally { Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", null); Directory.Delete(dir, true); }

sealed class DeferredSession : IChatSession
{
    public int Cancels;
    public ChatRequest? Request;
    public TaskCompletionSource Ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Action<ChatEvent>? callback;
    string id = "";
    public Task SendAsync(string requestId, ChatRequest request, Action<ChatEvent> onEvent, CancellationToken token = default)
    { id = requestId; Request = request; callback = onEvent; Ready.SetResult(); return Task.CompletedTask; }
    public void Cancel(string requestId) { Cancels++; }
    public void Emit(string kind, string text) => callback!(new(id, kind, text));
}
