using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace GameChatTerraria;

public sealed class ClientConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue("")]
    public string CodexExecutablePath { get; set; } = "";
}
