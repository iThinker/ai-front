using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace GameChatTerraria;

public sealed class ChatPlayer : ModPlayer
{
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (!PlayerInput.WritingText && Player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer && GameChatTerraria.ToggleChat.JustPressed)
            ModContent.GetInstance<ChatSystem>().Toggle();
    }
}
