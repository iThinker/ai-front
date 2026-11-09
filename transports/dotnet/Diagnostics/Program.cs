#nullable enable
using GameChat.Cli;

var live = args.Length == 3 && args[0] == "codex" && args[1] is "--live" or "--live-controller";
if ((!live && args.Length != 2) || args[0] is not ("claude" or "codex") || !Path.IsPathFullyQualified(args[^1]))
{
    Console.Error.WriteLine("Use: Diagnostics <claude|codex> <absolute-path>; or Diagnostics codex <--live|--live-controller> <absolute-path> for synthetic live requests.");
    return 2;
}
var executable = args[^1];
CliCapability capability;
bool? loggedIn;
string authMode;
if (args[0] == "codex")
{
    var result = await CodexReadinessCheck.CheckAsync(executable);
    (capability, loggedIn, authMode) = (result.Capability, result.LoggedIn, result.AuthMode);
}
else
{
    var result = await ClaudeReadinessCheck.CheckAsync(executable);
    (capability, loggedIn, authMode) = (result.Capability, result.LoggedIn, result.AuthMode);
}
Console.WriteLine($"Installed: {capability.Installed}; Version: {capability.Version}; Capability: {capability.Status}");
Console.WriteLine($"Logged in: {loggedIn?.ToString() ?? "unknown"}; Auth mode: {authMode}");
Console.WriteLine("Account entitlement, funding, policy and effective tool isolation are not verified.");
if (live)
{
    if (capability.Status != "experimental_unverified" || authMode != "chatgpt") return 1;
    var session = new CodexSession(executable, experimentalOptIn: true);
    ChatRequest[] requests =
    [
        new("Reply with exactly GAMECHAT_OK.", 0),
        new("Report the current and maximum health and mana values from the supplied context.", 1, "{\"health\":{\"current\":37,\"maximum\":100},\"mana\":{\"current\":12,\"maximum\":20}}")
    ];
    for (var i = 0; args[1] == "--live" && i < requests.Length; i++)
    {
        ChatEvent? terminal = null;
        await session.SendAsync($"smoke-{i + 1}", requests[i], e => { if (e.Kind is "completed" or "error" or "cancelled") terminal = e; });
        Console.WriteLine($"Turn {i + 1}: {terminal?.Kind ?? "missing"}; {terminal?.Text}");
        if (terminal?.Kind != "completed") return 1;
        var text = terminal.Text;
        var passed = i == 0 ? text.Trim() == "GAMECHAT_OK" : new[] { "37", "100", "12", "20" }.All(text.Contains);
        Console.WriteLine($"Synthetic check: {(passed ? "passed" : "failed")}");
        if (!passed) return 1;
    }
    if (args[1] == "--live") return 0;
    var health = 37;
    var controller = new ShowcaseController(session, () => new ContextSnapshot($"{{\"health\":{health}}}"));
    controller.Open();
    controller.Preview();
    if (!controller.Approve()) return 1;
    async Task<string?> ControllerTurn(string message)
    {
        if (!controller.Send(message)) return null;
        ChatEvent? terminal = null;
        while (controller.IsBusy)
        {
            controller.Drain(e => { if (e.Kind is "completed" or "error" or "cancelled") terminal = e; });
            if (controller.IsBusy) await Task.Delay(50);
        }
        return terminal?.Kind == "completed" ? terminal.Text : null;
    }
    var first = await ControllerTurn("Remember the code ORBIT42. Reply with exactly ORBIT42.");
    health = 58;
    var second = await ControllerTurn("Give the remembered code and current health value, with no other numbers.");
    var controllerPassed = first?.Trim() == "ORBIT42" && second?.Contains("ORBIT42") == true && second.Contains("58");
    Console.WriteLine($"Controller history and refreshed context: {(controllerPassed ? "passed" : "failed")}");
    controller.Revoke();
    var revoked = !controller.HasConsent;
    controller.Close();
    Console.WriteLine($"Controller revoke and close: {(revoked && !controller.IsOpen ? "passed" : "failed")}");
    if (!controllerPassed || !revoked || controller.IsOpen) return 1;
}
return 0;
