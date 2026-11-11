using System.Text.Json;
using System.Diagnostics;

if (args is ["--owned-child"])
{
    await Task.Delay(Timeout.Infinite);
    return 0;
}
if (args is ["--sleep"])
{
    using var child = StartChild();
    await Task.Delay(Timeout.Infinite);
    return 0;
}

var configurationPath = Path.Combine(AppContext.BaseDirectory, "fixture.json");
var configuration = File.Exists(configurationPath)
    ? JsonSerializer.Deserialize<FixtureConfiguration>(await File.ReadAllTextAsync(configurationPath))!
    : new FixtureConfiguration();

if (args is ["--version"])
{
    await Task.Delay(configuration.DelayMilliseconds);
    Console.WriteLine("codex-cli 0.167.0");
    return 0;
}
if (args is ["exec", "--help"])
{
    Console.WriteLine("--json --ephemeral --ignore-user-config --skip-git-repo-check --sandbox --disable");
    return 0;
}
if (args is ["login", "status"])
{
    Console.Error.WriteLine(configuration.LoginStatus);
    return configuration.LoginExitCode;
}
if (args is ["login"])
{
    Console.WriteLine("login");
    return 0;
}
if (args is ["-a", "never", "exec", ..])
{
    await Console.In.ReadToEndAsync();
    if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AIFRONT_UNSAFE_TEST"))) return 98;
    if (!configuration.HangOnSend)
    {
        Console.WriteLine("{\"type\":\"thread.started\"}");
        Console.WriteLine("{\"type\":\"turn.started\"}");
        Console.WriteLine(JsonSerializer.Serialize(new { type = "item.completed", item = new { type = "agent_message", text = configuration.ResponseText } }));
        Console.WriteLine("{\"type\":\"turn.completed\"}");
        return 0;
    }
    using var child = configuration.SpawnChild ? StartChild() : null;
    if (child != null) await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "send.child"), child.Id.ToString());
    Console.WriteLine("{\"type\":\"thread.started\"}");
    Console.WriteLine("{\"type\":\"turn.started\"}");
    await Console.Out.FlushAsync();
    var marker = Path.Combine(AppContext.BaseDirectory, "send.started");
    await File.WriteAllTextAsync(marker + ".tmp", Environment.ProcessId.ToString());
    File.Move(marker + ".tmp", marker, true);
    await Task.Delay(Timeout.Infinite);
}
return 99;

static Process StartChild()
{
    var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
    if (string.Equals(Path.GetFileNameWithoutExtension(Environment.ProcessPath), "dotnet", StringComparison.OrdinalIgnoreCase))
        start.ArgumentList.Add(typeof(FixtureConfiguration).Assembly.Location);
    start.ArgumentList.Add("--owned-child");
    return Process.Start(start) ?? throw new InvalidOperationException("Fixture child did not start.");
}

sealed record FixtureConfiguration(string LoginStatus = "Not logged in", int LoginExitCode = 1, int DelayMilliseconds = 0, bool HangOnSend = false, bool SpawnChild = false, string ResponseText = "Health is 42");
