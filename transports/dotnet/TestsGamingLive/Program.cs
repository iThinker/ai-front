using GameChat.Cli;
using System.Text.Json;

if (args.Length != 3 || args[0] != "--live" || !Path.IsPathFullyQualified(args[1]) || !Path.IsPathFullyQualified(args[2]))
{
    Console.Error.WriteLine("Usage: TestsGamingLive --live <absolute-codex-path> <absolute-result-path>");
    return 2;
}
const string guidance = "Help with Terraria using this partial state. Do not assume unlisted inventory. Give brief practical advice, do not perform actions, and respect the player's spoiler preference.";
const string context = """
{"game":"Terraria","gameVersion":"1.4.4.9","spoilersAllowed":false,"health":37,"healthMax":100,"mana":12,"manaMax":20,"biome":{"forest":true,"corruption":false,"crimson":false,"hallow":false,"jungle":false,"snow":false,"desert":false,"dungeon":false},"depth":"surface","daytime":true,"difficulty":"classic","heldItem":"Copper Pickaxe","hotbar":["Copper Pickaxe","Copper Shortsword","empty","empty","empty","empty","empty","empty","empty","empty"],"equipment":["empty","empty","empty","empty","empty","empty","empty","empty","empty","empty"],"progression":{"hardmode":false,"eye":false,"evilBoss":false,"skeletron":false,"wallOfFlesh":false}}
""";
var chat = new ShowcaseController(new CodexSession(args[1], true), () => new ContextSnapshot(context, guidance));
chat.Open(); chat.Preview();
var fingerprint = chat.PreviewFingerprint;
if (!chat.Approve()) throw new Exception("Consent approval failed.");
chat.Close(); chat.Open(); chat.Preview();
var restored = chat.RestoreConsent(fingerprint);
if (!restored || !chat.Send("Name the game, my current and maximum health, and my held item. Give one brief practical next step without spoilers.")) throw new Exception("Restored send failed.");
ChatEvent? terminal = null;
while (chat.IsBusy)
{
    chat.Drain(e => { if (e.Kind is "completed" or "error" or "cancelled") terminal = e; });
    if (chat.IsBusy) await Task.Delay(50);
}
var text = terminal?.Text ?? "";
var passed = terminal?.Kind == "completed" && text.Contains("Terraria", StringComparison.OrdinalIgnoreCase) && text.Contains("37") && text.Contains("100") && text.Contains("Copper Pickaxe", StringComparison.OrdinalIgnoreCase);
var report = new { synthetic = true, consentRestored = restored, terminal = terminal?.Kind, text, factualChecksPassed = passed, spoilerPreference = "manual review" };
Directory.CreateDirectory(Path.GetDirectoryName(args[2])!);
await File.WriteAllTextAsync(args[2], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine(JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;
