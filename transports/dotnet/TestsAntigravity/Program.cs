using GameChat.Cli;
using System.Text.Json;

if (OperatingSystem.IsWindows()) { Console.WriteLine("Fixture requires a POSIX shell."); return; }
var dir = Path.Combine(Path.GetTempPath(), "antigravity-fixture-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
try
{
    var exe = Path.Combine(dir, "agy");
    var capture = Path.Combine(dir, "input");
    var argsPath = Path.Combine(dir, "args");
    var output = Path.Combine(dir, "output");
    var hang = Path.Combine(dir, "hang");
    var prelude = Path.Combine(dir, "prelude");
    var fixture = "#!/bin/sh\ncase \"$1\" in\n--version) echo 1.5.3; exit;;\n--help) echo '--input-format --output-format --disable-slash-commands --settings' >&2; exit;;\nesac\nprintf '%s\\n' \"$@\" > '" + argsPath + "'\n[ -z \"$OPENAI_API_KEY\" ] || exit 3\n[ -z \"$(ls -A .)\" ] || exit 4\n[ ! -f '" + prelude + "' ] || cat '" + prelude + "'\ncat > '" + capture + "'\n[ ! -f '" + hang + "' ] || sleep 30\ncat '" + output + "'\n";
    await File.WriteAllTextAsync(exe, fixture);
    File.SetUnixFileMode(exe, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    var session = new AntigravitySession(exe, true);
    Assert((await session.CheckAsync()).Status == "experimental_unverified", "capability with help on stderr");
    Assert((await new AntigravitySession(Path.Combine(dir, "missing"), true).CheckAsync()).Status == "cli_not_found", "missing executable");
    var init = "{\"event\":\"init\",\"init\":{\"permission_mode\":\"strict\",\"tools\":[\"run_command\"]}}";
    var step1 = "{\"event\":\"step_update\",\"step_update\":{\"step_type\":\"agent_response\",\"state\":\"ACTIVE\",\"text_delta\":\"hel\"}}";
    var step2 = "{\"event\":\"step_update\",\"step_update\":{\"step_type\":\"agent_response\",\"state\":\"DONE\",\"text_delta\":\"lo\"}}";
    var result = "{\"event\":\"result\",\"result\":{\"status\":\"SUCCESS\",\"response\":\"hello\"}}";
    Environment.SetEnvironmentVariable("OPENAI_API_KEY", "fixture-secret");
    var events = await Run(init, step1, step2, result);
    Assert(events.Single().Kind == "completed" && events[0].Text == "hello", "fragmented response");
    using var payload = JsonDocument.Parse(await File.ReadAllTextAsync(capture));
    var message = payload.RootElement.GetProperty("message").GetProperty("content").GetString()!;
    Assert(payload.RootElement.GetProperty("event").GetString() == "user" && message.Contains("\"health\":42") && message.Contains("previous") && message.Contains("guidance"), "payload");
    var flags = await File.ReadAllTextAsync(argsPath);
    Assert(flags.Contains("--disable-slash-commands") && flags.Contains("read_file(*)") && flags.Contains("historySize"), "settings");
    Assert((await Run(init, "{\"event\":\"step_update\",\"step_update\":{\"step_type\":\"tool\"}}", result)).Single().Kind == "error", "tool rejection");
    Assert((await Run(init, "{\"event\":\"result\",\"result\":{\"status\":\"ERROR\",\"error\":\"secret\"}}" )).Single().Text == "CLI request failed.", "sanitized failure");
    Assert((await Run(init, result, result)).Single().Kind == "error", "post-terminal event");
    await File.WriteAllLinesAsync(prelude, new[] { init }.Concat(Enumerable.Repeat("{\"event\":\"step_update\",\"step_update\":{\"step_type\":\"user_input\"}}", 2000)));
    await File.WriteAllLinesAsync(output, [result]);
    var pressureEvents = new List<ChatEvent>();
    var largeHistory = Enumerable.Range(0, 4).Select(_ => new ChatTurn(new string('a', 7000), new string('b', 7000))).ToArray();
    await session.SendAsync("pressure", new("test", 0, History: largeHistory), pressureEvents.Add).WaitAsync(TimeSpan.FromSeconds(10));
    Assert(pressureEvents.Single().Kind == "completed", "concurrent stdin and stdout");
    await File.WriteAllTextAsync(prelude, "invalid json\n");
    var failureEvents = new List<ChatEvent>();
    await session.SendAsync("failure", new("test", 0, History: largeHistory), failureEvents.Add).WaitAsync(TimeSpan.FromSeconds(10));
    Assert(failureEvents.Single().Kind == "error", "failed reader stops writer");
    File.Delete(prelude);
    using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
    var cancelledEvents = new List<ChatEvent>();
    await session.SendAsync("cancel", new("test", 0), cancelledEvents.Add, cancelled.Token);
    Assert(cancelledEvents.Single().Kind == "cancelled", "cancellation");
    await File.WriteAllTextAsync(hang, "");
    File.Delete(capture);
    var runningEvents = new List<ChatEvent>();
    var running = session.SendAsync("running", new("test", 0), runningEvents.Add);
    for (var i = 0; i < 100 && !File.Exists(capture); i++) await Task.Delay(20);
    Assert(File.Exists(capture), "process started");
    session.Cancel("running");
    await running.WaitAsync(TimeSpan.FromSeconds(5));
    Assert(runningEvents.Single().Kind == "cancelled", "running cancellation");
    Console.WriteLine("Antigravity offline fixtures passed.");

    async Task<List<ChatEvent>> Run(params string[] lines)
    {
        await File.WriteAllLinesAsync(output, lines);
        var found = new List<ChatEvent>();
        await session.SendAsync(Guid.NewGuid().ToString(), new("hi", 1, "{\"health\":42}", "guidance", [new("previous", "reply")]), found.Add);
        return found;
    }
}
finally { Directory.Delete(dir, true); Environment.SetEnvironmentVariable("OPENAI_API_KEY", null); }
static void Assert(bool condition, string name) { if (!condition) throw new Exception(name); }
