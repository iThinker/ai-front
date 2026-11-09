using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace GameChatTerraria;

public sealed class ChatPlayer : ModPlayer
{
    public override void SetControls()
    {
        if (Player.whoAmI != Main.myPlayer || !ModContent.GetInstance<ChatSystem>().IsOpen) return;
        Player.controlUp = Player.controlDown = Player.controlLeft = Player.controlRight = false;
        Player.controlJump = Player.controlUseItem = Player.controlUseTile = Player.controlHook = false;
        Player.controlMount = Player.controlThrow = Player.controlQuickHeal = Player.controlQuickMana = false;
    }

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (!PlayerInput.WritingText && Player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer && GameChatTerraria.ToggleChat.JustPressed)
            ModContent.GetInstance<ChatSystem>().Toggle();
    }
}
