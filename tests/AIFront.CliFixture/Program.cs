using System.Text.Json;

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
if (configuration.HangOnSend && args is ["-a", "never", "exec", ..])
{
    await Console.In.ReadToEndAsync();
    Console.WriteLine("{\"type\":\"thread.started\"}");
    Console.WriteLine("{\"type\":\"turn.started\"}");
    await Console.Out.FlushAsync();
    var marker = Path.Combine(AppContext.BaseDirectory, "send.started");
    await File.WriteAllTextAsync(marker + ".tmp", Environment.ProcessId.ToString());
    File.Move(marker + ".tmp", marker, true);
    await Task.Delay(Timeout.Infinite);
}
return 99;

sealed record FixtureConfiguration(string LoginStatus = "Not logged in", int LoginExitCode = 1, int DelayMilliseconds = 0, bool HangOnSend = false);
