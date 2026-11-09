using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace GameChatTerraria;

public sealed class ClientConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;
    [DefaultValue("Fixture")] public string LastProvider { get; set; } = "Fixture";
    [DefaultValue("")] public string CodexExecutablePath { get; set; } = "";
    [DefaultValue("")] public string AntigravityExecutablePath { get; set; } = "";
    [DefaultValue("")] public string CopilotExecutablePath { get; set; } = "";
    [DefaultValue("")] public string CodexApprovedContextFingerprint { get; set; } = "";
    [DefaultValue("")] public string AntigravityApprovedContextFingerprint { get; set; } = "";
    [DefaultValue("")] public string CopilotApprovedContextFingerprint { get; set; } = "";
    [DefaultValue("")] public string ClaudeApprovedContextFingerprint { get; set; } = "";
    [DefaultValue("")] public string FixtureApprovedContextFingerprint { get; set; } = "";
    [DefaultValue("")] public string ClaudeExecutablePath { get; set; } = "";
}
