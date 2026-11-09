using System.Text.Json;
using GameChat.Cli;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace GameChat.Stardew;

internal sealed class ChatMenu : IClickableMenu
{
    private const string Guidance = "Help the player using only the shared game state; do not change the game.";
    private readonly ShowcaseController controller;
    private readonly string label;
    private readonly TextBox input;
    private readonly CancellationTokenSource preflightCancellation = new();
    private readonly Task<CliCapability>? preflight;
    private bool canSend;
    private bool preflightHandled;
    private int previewScroll;
    private bool previewReviewed;
    private string response = "";
    private string lastMessage = "";
    private int scroll;
    private string status = "Review context before enabling it.";
    private bool sharing;
    private bool closed;
    private ContextSnapshot? preview;

    public ChatMenu(IChatSession session, string label, bool experimentalCli, ClaudeCodeSession? cli, string? preflightError)
        : base(Math.Max(0, (Game1.uiViewport.Width - 800) / 2), Math.Max(0, (Game1.uiViewport.Height - 600) / 2), 800, 600, false)
    {
        this.label = label;
        canSend = !experimentalCli;
        if (cli != null)
        {
            status = "Checking CLI version and supported flags...";
            var token = preflightCancellation.Token;
            preflight = Task.Run(() => cli.CheckAsync(token));
        }
        else if (experimentalCli) status = preflightError ?? "CLI unavailable.";
        controller = new ShowcaseController(session, Capture);
        controller.Open();
        try { preview = controller.Preview(); } catch { status = "Context unavailable."; }
        input = new TextBox(Game1.content.Load<Texture2D>("LooseSprites\\textBox"), null, Game1.smallFont, Color.Black)
        {
            X = xPositionOnScreen + 32, Y = yPositionOnScreen + 478, Width = 570,
            Selected = true
        };
    }

    private static ContextSnapshot Capture()
    {
        if (!Context.IsWorldReady || Context.IsMultiplayer || Game1.player == null || Game1.currentLocation == null)
            throw new InvalidOperationException("Single-player world is unavailable.");
        string location = new string((Game1.currentLocation.Name ?? "").Where(c => c >= ' ' && c <= '~').Take(24).ToArray());
        var json = JsonSerializer.Serialize(new
        {
            location,
            season = Game1.currentSeason,
            day = Game1.dayOfMonth,
            time = Game1.timeOfDay,
            health = Game1.player.health,
            maxHealth = Game1.player.maxHealth
        });
        return new ContextSnapshot(json, Guidance);
    }

    public void Pump()
    {
        if (preflight != null && !preflightHandled && preflight.IsCompleted)
        {
            preflightHandled = true;
            var result = preflight.IsCompletedSuccessfully ? preflight.Result : null;
            canSend = result?.Installed == true && result.Status == "experimental_unverified";
            status = canSend ? "CLI flags detected; billing and safety unverified." : "CLI unavailable or unsupported; check setup.";
        }
        controller.Drain(e =>
        {
            switch (e.Kind)
            {
                case "delta": response += e.Text; status = "Receiving..."; break;
                case "completed": response += e.Text; status = "Finished."; break;
                case "cancelled": status = "Stopped."; break;
                case "error": status = string.IsNullOrEmpty(e.Text) ? "Request failed." : e.Text; break;
            }
            if (response.Length > 8192) response = response[^8192..];
        });
    }

    public void Close()
    {
        if (closed) return;
        closed = true;
        sharing = false;
        input.Selected = false;
        preflightCancellation.Cancel();
        if (preflight == null) preflightCancellation.Dispose();
        else _ = preflight.ContinueWith(_ => preflightCancellation.Dispose(), TaskScheduler.Default);
        controller.Close();
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape) { Close(); exitThisMenu(); }
        else if (key == Keys.Enter) Send();
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (new Rectangle(xPositionOnScreen + 32, yPositionOnScreen + 478, 570, 48).Contains(x, y)) input.Selected = true;
        else if (new Rectangle(xPositionOnScreen + 620, yPositionOnScreen + 478, 140, 48).Contains(x, y)) Send();
        else if (new Rectangle(xPositionOnScreen + 32, yPositionOnScreen + 535, 190, 40).Contains(x, y)) ToggleSharing();
        else if (new Rectangle(xPositionOnScreen + 240, yPositionOnScreen + 535, 115, 40).Contains(x, y)) { controller.Stop(); status = "Stopped."; }
        else if (new Rectangle(xPositionOnScreen + 375, yPositionOnScreen + 535, 115, 40).Contains(x, y)) { controller.Clear(); response = ""; lastMessage = ""; status = "Cleared."; }
        else if (new Rectangle(xPositionOnScreen + 620, yPositionOnScreen + 535, 140, 40).Contains(x, y)) { Close(); exitThisMenu(); }
    }

    private void ToggleSharing()
    {
        if (sharing) { controller.Revoke(); preview = null; previewReviewed = false; previewScroll = 0; sharing = false; status = "Context sharing revoked."; }
        else
        {
            try
            {
                if (preview == null) { preview = controller.Preview(); previewScroll = 0; previewReviewed = false; status = "Review the full preview, then allow context."; return; }
                if (!previewReviewed) { status = "Scroll through the full context and guidance first."; return; }
                sharing = controller.Approve();
                status = sharing ? "Context sharing enabled for these fields." : "Review context before enabling it.";
            }
            catch { sharing = false; status = "Context unavailable; sharing remains off."; }
        }
    }

    private void Send()
    {
        if (!canSend) { status = "CLI not ready; see code.claude.com/docs/en/setup"; return; }
        var message = input.Text.Trim();
        if (message.Length == 0) return;
        try
        {
            if (!controller.Send(message)) { sharing = controller.HasConsent; if (!sharing) { preview = null; previewReviewed = false; previewScroll = 0; } status = string.IsNullOrEmpty(controller.LastError) ? "Unable to send." : controller.LastError; return; }
            lastMessage = message;
            scroll = 0;
            input.Text = "";
            response = "";
            status = "Sending...";
        }
        catch { status = "Unable to send; review context and try again."; }
    }

    public override void receiveScrollWheelAction(int direction)
    {
        if (!sharing && preview != null && Game1.getOldMouseY() < yPositionOnScreen + 265) previewScroll = Math.Max(0, previewScroll + (direction < 0 ? 1 : -1));
        else scroll = Math.Max(0, scroll + (direction > 0 ? 1 : -1));
    }

    public override void draw(SpriteBatch b)
    {
        Game1.drawDialogueBox(xPositionOnScreen, yPositionOnScreen, width, height, false, true);
        int x = xPositionOnScreen + 32, y = yPositionOnScreen + 24;
        DrawText(b, label, x, y); y += 32;
        DrawText(b, sharing ? "Context: ON (refreshed on send)" : "Context: OFF - review before enabling", x, y); y += 30;
        if (preview != null)
        {
            var review = Game1.parseText("Fields: " + preview.Json + "\nGuidance: " + preview.Guidance, Game1.smallFont, 730).Split('\n');
            int maxScroll = Math.Max(0, review.Length - 5);
            previewScroll = Math.Min(previewScroll, maxScroll);
            foreach (var line in review.Skip(previewScroll).Take(5)) { DrawText(b, line, x, y); y += 28; }
            if (previewScroll == maxScroll) previewReviewed = true;
            DrawText(b, maxScroll > 0 ? "Scroll to review context and guidance" : "Context and guidance shown above", x, yPositionOnScreen + 238);
        }
        else DrawText(b, "Context sharing off. Click Allow context to review.", x, y);
        y = yPositionOnScreen + 265;
        var lines = Game1.parseText("You: " + lastMessage + "\nReply: " + response, Game1.smallFont, 730).Split('\n');
        int start = Math.Max(0, lines.Length - 5 - scroll);
        foreach (var line in lines.Skip(start).Take(5)) { DrawText(b, line, x, y); y += 28; }
        DrawText(b, status, x, yPositionOnScreen + 442);
        input.Draw(b);
        DrawText(b, "Send", xPositionOnScreen + 630, yPositionOnScreen + 488);
        DrawText(b, sharing ? "Revoke" : "Allow context", x, yPositionOnScreen + 542);
        DrawText(b, "Stop", xPositionOnScreen + 240, yPositionOnScreen + 542);
        DrawText(b, "Clear", xPositionOnScreen + 375, yPositionOnScreen + 542);
        DrawText(b, "Close", xPositionOnScreen + 620, yPositionOnScreen + 542);
        drawMouse(b);
    }

    private static void DrawText(SpriteBatch b, string text, int x, int y) => b.DrawString(Game1.smallFont, text, new Vector2(x, y), Color.Black);
}
