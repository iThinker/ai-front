using GameChat.Cli;

if (args.Length != 1 || !Path.IsPathFullyQualified(args[0]))
{
    Console.Error.WriteLine("Provide the absolute path to the player-installed Claude executable.");
    return 2;
}
var result = await ClaudeReadinessCheck.CheckAsync(args[0]);
Console.WriteLine($"Installed: {result.Capability.Installed}; Version: {result.Capability.Version}; Capability: {result.Capability.Status}");
Console.WriteLine($"Logged in: {result.LoggedIn?.ToString() ?? "unknown"}; Auth mode: {result.AuthMode}");
Console.WriteLine("Account entitlement, funding, policy and effective tool isolation are not verified.");
return 0;
