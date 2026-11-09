using GameChat.Cli;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace GameChat.Stardew;

internal sealed class ModConfig
{
    public SButton OpenKey { get; set; } = SButton.F8;
    public bool ExperimentalCli { get; set; }
    public string CliPath { get; set; } = "";
}

internal sealed class ModEntry : Mod
{
    private ModConfig config = new();
    private ChatMenu? menu;

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.Display.MenuChanged += OnMenuChanged;
        helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button != config.OpenKey || !Context.IsWorldReady || Context.IsMultiplayer || Game1.activeClickableMenu != null)
            return;
        Helper.Input.Suppress(e.Button);
        IChatSession session = new OfflineFixture();
        ClaudeCodeSession? cli = null;
        string label = "OFFLINE FIXTURE - no AI";
        string? preflightError = null;
        if (config.ExperimentalCli)
        {
            label = "EXPERIMENTAL CLI - funding unverified";
            if (!Path.IsPathFullyQualified(config.CliPath))
                preflightError = "Set an absolute CLI path in config.json.";
            else
                session = cli = new ClaudeCodeSession(config.CliPath, experimentalOptIn: true);
        }
        menu = new ChatMenu(session, label, config.ExperimentalCli, cli, preflightError);
        Game1.activeClickableMenu = menu;
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (menu == null) return;
        if (!Context.IsWorldReady || Context.IsMultiplayer)
        {
            if (Game1.activeClickableMenu == menu) Game1.activeClickableMenu = null;
            Close();
        }
        else if (Game1.activeClickableMenu != menu) Close();
        else menu.Pump();
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        if (menu != null && e.OldMenu == menu && e.NewMenu != menu) Close();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e) => Close();
    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e) => Close();
    private void Close() { menu?.Close(); menu = null; }
}
