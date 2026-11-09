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
    [DefaultValue("")] public string ClaudeExecutablePath { get; set; } = "";
}
