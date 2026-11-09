using Terraria.ModLoader;

namespace GameChatTerraria;

public sealed class GameChatTerraria : Mod
{
    internal static ModKeybind ToggleChat;

    public override void Load() => ToggleChat = KeybindLoader.RegisterKeybind(this, "ToggleChat", "O");
    public override void Unload() => ToggleChat = null;
}
