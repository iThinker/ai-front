using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace GameChatTerraria;

[Autoload(Side = ModSide.Client)]
public sealed class ChatSystem : ModSystem
{
    private UserInterface ui;
    private ChatPanel panel;
    private bool open;

    public override void Load()
    {
        panel = new ChatPanel();
        panel.Activate();
        ui = new UserInterface();
    }

    internal void Toggle()
    {
        if (open) Close();
        else if (!Main.gameMenu && Main.netMode == NetmodeID.SinglePlayer) {
            open = true;
            panel.Open();
            ui.SetState(panel);
        }
    }

    internal void Close()
    {
        if (!open) return;
        open = false;
        panel.Close();
        ui.SetState(null);
    }

    public override void OnWorldUnload() => Close();
    public override void Unload() { Close(); ui = null; panel = null; }

    public override void UpdateUI(GameTime gameTime)
    {
        if (!open) return;
        if (Main.gameMenu || Main.netMode != NetmodeID.SinglePlayer) { Close(); return; }
        ui.Update(gameTime);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (index >= 0 && open)
            layers.Insert(index, new LegacyGameInterfaceLayer("Game Chat: panel", () => {
                ui.Draw(Main.spriteBatch, new GameTime());
                return true;
            }, InterfaceScaleType.UI));
    }
}
