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
    private UserInterface launcherUi;
    private ChatPanel panel;
    private bool open;

    public override void Load()
    {
        panel = new ChatPanel();
        panel.Activate();
        ui = new UserInterface();
        var launcher = new ChatLauncher(Toggle);
        launcher.Activate();
        launcherUi = new UserInterface();
        launcherUi.SetState(launcher);
    }

    internal bool IsOpen => open;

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
        if (ReferenceEquals(Main.CurrentInputTextTakerOverride, panel)) Main.CurrentInputTextTakerOverride = null;
        ui.SetState(null);
    }

    public override void OnWorldUnload() => Close();
    public override void Unload() { Close(); ui = null; launcherUi = null; panel = null; }

    public override void PostUpdateInput()
    {
        if (open && Main.CurrentInputTextTakerOverride == null) Main.CurrentInputTextTakerOverride = panel;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (Main.gameMenu || Main.netMode != NetmodeID.SinglePlayer) { Close(); return; }
        launcherUi.Update(gameTime);
        if (open) ui.Update(gameTime);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (index >= 0 && !Main.gameMenu && Main.netMode == NetmodeID.SinglePlayer)
            layers.Insert(index, new LegacyGameInterfaceLayer("Game Chat: panel", () => {
                launcherUi.Draw(Main.spriteBatch, new GameTime());
                if (open) ui.Draw(Main.spriteBatch, new GameTime());
                return true;
            }, InterfaceScaleType.UI));
    }
}
