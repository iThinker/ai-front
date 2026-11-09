using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace GameChatTerraria;

internal sealed class ChatLauncher : UIState
{
    private readonly Action toggle;
    private UITextPanel<string> button;

    internal ChatLauncher(Action toggle) => this.toggle = toggle;

    public override void OnInitialize()
    {
        button = new UITextPanel<string>("AI Chat", 0.7f);
        button.Left.Set(20, 0);
        button.Top.Set(-50, 1);
        button.Width.Set(100, 0);
        button.Height.Set(34, 0);
        button.OnLeftClick += (_, _) => toggle();
        Append(button);
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (button.IsMouseHovering) Main.LocalPlayer.mouseInterface = true;
    }
}
