using GameChat.Cli;

static void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
if (args.Length != 0)
{
    var capability = await new CopilotSession(Path.GetFullPath(args[0])).CheckAsync();
    Console.WriteLine($"{capability.Status} {capability.Version}");
    return;
}
var directory = Path.Combine(Path.GetTempPath(), "gamechat-copilot-test-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
var script = Path.Combine(directory, "copilot");
var pressure = Path.Combine(directory, "pressure");
try
{
    await File.WriteAllTextAsync(script, """
        #!/bin/sh
        case "$1" in
        --version) echo 'GitHub Copilot CLI 1.0.107.'; exit 0;;
        --help) echo '--silent --stream --model --available-tools --deny-tool --disable-builtin-mcps --no-custom-instructions --no-auto-update --no-ask-user --disallow-temp-dir --disable-client-telemetry --sync-session --log-level'; exit 0;;
        esac
        [ -z "$GH_TOKEN$GITHUB_TOKEN$COPILOT_GITHUB_TOKEN$COPILOT_PROVIDER_BASE_URL" ] || exit 7
        [ "$(basename "$COPILOT_PROVIDERS_CONFIG")" = providers.json ] || exit 8
        [ "$(cd "$(dirname "$COPILOT_PROVIDERS_CONFIG")" && pwd -P)" = "$(pwd -P)" ] || exit 8
        [ "$(cat "$COPILOT_PROVIDERS_CONFIG")" = '{"providers":[],"models":[]}' ] || exit 8
        case " $* " in *' --model auto '*) ;; *) exit 9;; esac
        case " $* " in *' --available-tools=gamechat_no_tools '*) ;; *) exit 9;; esac
        case "$*" in *secret-message*) exit 10;; esac
        if [ -f "$(dirname "$0")/pressure" ]; then
          head -c "$(cat "$(dirname "$0")/pressure")" /dev/zero | tr '\000' x
          cat >/dev/null
          exit 0
        fi
        input=$(cat)
        case "$input" in *"input envelope supplied by the host application"*"Do not echo the input envelope"*'"response_format":"markdown"'*) ;; *) exit 12;; esac
        case "$input" in *secret-message*'"health":42'*'old question'*)
          if [ -f "$(dirname "$0")/reply" ]; then cat "$(dirname "$0")/reply"; else echo 'fixture reply'; fi;;
          *) exit 11;; esac
        """);
    System.Diagnostics.Process.Start("chmod", $"+x {script}")!.WaitForExit();
    Environment.SetEnvironmentVariable("GH_TOKEN", "not-a-token");
    Environment.SetEnvironmentVariable("COPILOT_PROVIDER_BASE_URL", "https://example.invalid");
    var session = new CopilotSession(script, true);
    Assert((await session.CheckAsync()).Status == "experimental_unverified", "capability");
    var events = new List<ChatEvent>();
    await session.SendAsync("r1", new ChatRequest("secret-message", 1, "{\"health\":42}", null, [new("old question", "old answer")]), events.Add);
    Assert(events.Count == 1 && events[0].Kind == "completed" && events[0].Text == "fixture reply", "request boundary");
    const string responseWrapper = "{\"response\":\"You’re using the AI-front test app.\"}";
    await File.WriteAllTextAsync(Path.Combine(directory, "reply"), responseWrapper);
    events.Clear();
    await session.SendAsync("wrapper", new ChatRequest("secret-message", 1, "{\"health\":42}", null, [new("old question", "old answer")]), events.Add);
    Assert(events.Count == 1 && events[0].Kind == "completed" && events[0].Text == responseWrapper, "silent Copilot stdout is content, normalized above the wire adapter");
    await File.WriteAllTextAsync(pressure, "60000");
    events.Clear();
    using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
        await session.SendAsync("pressure", new ChatRequest(new string('m', 16000), 1, History: [new(new string('h', 60000), "answer")]), events.Add, timeout.Token);
    Assert(events.Count == 1 && events[0].Kind == "completed" && events[0].Text == new string('x', 60000), "concurrent stdin and stdout");
    await File.WriteAllTextAsync(pressure, "70000");
    events.Clear();
    using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
        await session.SendAsync("oversize", new ChatRequest(new string('m', 16000), 1, History: [new(new string('h', 60000), "answer")]), events.Add, timeout.Token);
    Assert(events.Count == 1 && events[0].Kind == "error", "oversized output stops blocked writer");
    events.Clear();
    using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
    await session.SendAsync("r2", new ChatRequest("test", 1), events.Add, cancelled.Token);
    Assert(events.Count == 1 && events[0].Kind == "cancelled", "cancellation");
    Console.WriteLine("Copilot offline fixture passed.");
}
finally { Directory.Delete(directory, true); }
