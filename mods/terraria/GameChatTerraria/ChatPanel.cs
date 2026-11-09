using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using GameChat.Cli;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.UI;

namespace GameChatTerraria;

internal sealed class ChatPanel : UIState
{
    private const string Guidance = "Help the player understand the game. Do not perform game actions.";
    private readonly ShowcaseController chat = new(new OfflineFixture(), Capture);
    private UIText status, preview, response;
    private UITextPanel<string> messageField, pathField;
    private UIPanel panel;
    private string message = "", path = "", reply = "", focused = "";
    private string provider = "OFFLINE FIXTURE";
    private bool cliSelectionPending;
    private bool open;
    private bool previewVisible;
    private Task<(CliCapability Capability, bool? LoggedIn, string AuthMode)> preflight;
    private string selectedProvider;
    private CancellationTokenSource preflightCancellation;
    private string selectedPath;
    private string selectionStatus = "";

    public override void OnInitialize()
    {
        panel = new UIPanel();
        panel.Left.Set(20, 0); panel.Top.Set(80, 0);
        panel.Width.Set(620, 0); panel.Height.Set(510, 0);
        Append(panel);
        Label("Game Chat — OFFLINE FIXTURE by default", 8, 4, 0.85f);
        status = Label("Context sharing is off.", 8, 30, 0.7f);
        preview = Label("Review shows current health and mana JSON and guidance.", 8, 55, 0.65f);
        preview.Width.Set(585, 0); preview.IsWrapped = true;
        response = Label("Reply appears here.", 8, 150, 0.7f);
        response.Width.Set(585, 0); response.IsWrapped = true;
        messageField = Button("Click to type message", 8, 270, 580, () => Focus("message"));
        Button("Send", 8, 310, 90, Send);
        Button("Stop", 105, 310, 90, () => chat.Stop());
        Button("Clear", 202, 310, 90, () => { chat.Clear(); reply = ""; });
        Button("Review", 299, 310, 90, Review);
        Button("Share", 396, 310, 90, Share);
        Button("Revoke", 493, 310, 90, Revoke);
        pathField = Button("Click to enter absolute provider CLI path", 8, 355, 580, () => Focus("path"));
        Button("Use Codex", 8, 395, 140, () => UseCli("Codex"));
        Button("Use Claude", 155, 395, 140, () => UseCli("Claude"));
        Button("Use fixture", 302, 395, 140, UseFixture);
        Button("Close", 449, 395, 139, () => Terraria.ModLoader.ModContent.GetInstance<ChatSystem>().Close());
        Label("CLI sends chat and approved context externally; terms and billing unverified.", 8, 445, 0.62f);
    }

    private UIText Label(string value, float x, float y, float scale)
    {
        var label = new UIText(value, scale);
        label.Left.Set(x, 0); label.Top.Set(y, 0); panel.Append(label);
        return label;
    }

    private UITextPanel<string> Button(string text, float x, float y, float width, Action action)
    {
        var button = new UITextPanel<string>(text, 0.7f);
        button.Left.Set(x, 0); button.Top.Set(y, 0); button.Width.Set(width, 0); button.Height.Set(34, 0);
        button.OnLeftClick += (_, _) => { Blur(); action(); };
        panel.Append(button);
        return button;
    }

    private static ContextSnapshot Capture()
    {
        Player p = Main.LocalPlayer;
        return new ContextSnapshot(JsonSerializer.Serialize(new { health = p.statLife, healthMax = p.statLifeMax2, mana = p.statMana, manaMax = p.statManaMax2 }), Guidance);
    }

    internal void Open()
    {
        chat.Open();
        if (path.Length == 0) path = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>().CodexExecutablePath ?? "";
        open = true; selectionStatus = cliSelectionPending ? "CLI unavailable" : "";
        reply = ""; focused = "";
        Notice("Review shows current health and mana JSON and guidance.");
    }

    internal void Close()
    {
        open = false;
        CancelPreflight();
        chat.Close();
        Blur();
        message = ""; reply = "";
    }

    private void Notice(string text) { previewVisible = false; preview.SetText(text); }

    private void Focus(string field) { focused = field; Main.clrInput(); PlayerInput.WritingText = true; }
    private void Blur() { if (focused.Length != 0) PlayerInput.WritingText = false; focused = ""; }
    private void Review()
    {
        focused = "";
        try {
            var snapshot = chat.Preview();
            preview.SetText(snapshot.Json.Replace(",", ",\n") + "\nGuidance: " + snapshot.Guidance);
            previewVisible = true;
        }
        catch { Notice("Unable to capture context. Sharing remains off."); }
    }
    private void Share() { focused = ""; if (!previewVisible || !chat.Approve()) Notice("Review context before sharing."); }
    private void Revoke() { focused = ""; chat.Revoke(); Notice("Context sharing revoked."); }
    private void Send()
    {
        focused = "";
        if (cliSelectionPending) { Notice("Select an available CLI or choose the offline fixture."); return; }
        if (chat.Send(message)) { message = ""; reply = ""; }
        else Notice(chat.IsBusy ? "A reply is already in progress." : "Enter a message and review any context error.");
    }
    private void UseFixture() { CancelPreflight(); focused = ""; chat.Switch(new OfflineFixture()); chat.Open(); provider = "OFFLINE FIXTURE"; cliSelectionPending = false; reply = ""; selectionStatus = ""; Notice("Review context before sharing."); }
    private void UseCli(string choice)
    {
        focused = "";
        CancelPreflight();
        cliSelectionPending = true;
        selectedProvider = choice;
        selectionStatus = choice + " unavailable";
        chat.Switch(new OfflineFixture()); chat.Open(); provider = "NO PROVIDER"; reply = "";
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path)) { Notice("Enter an existing absolute CLI path."); return; }
        selectedPath = path;
        preflightCancellation = new CancellationTokenSource();
        var token = preflightCancellation.Token;
        var chosen = selectedPath;
        Notice("Checking the selected CLI; context sharing is off.");
        selectionStatus = "Checking CLI...";
        preflight = Task.Run(async () => {
            if (choice == "Codex") {
                var result = await CodexReadinessCheck.CheckAsync(chosen, token);
                return (result.Capability, result.LoggedIn, result.AuthMode);
            }
            var resultClaude = await ClaudeReadinessCheck.CheckAsync(chosen, token);
            return (resultClaude.Capability, resultClaude.LoggedIn, resultClaude.AuthMode);
        });
    }

    private void CancelPreflight()
    {
        var source = preflightCancellation;
        var task = preflight;
        preflight = null;
        preflightCancellation = null;
        if (source == null) return;
        source.Cancel();
        if (task == null || task.IsCompleted) source.Dispose();
        else _ = task.ContinueWith(_ => source.Dispose(), TaskScheduler.Default);
    }

    private void PollPreflight()
    {
        if (preflight == null || !preflight.IsCompleted) return;
        var result = preflight.IsCompletedSuccessfully ? preflight.Result : default;
        var chosen = selectedPath;
        CancelPreflight();
        selectionStatus = "";
        if (!open) return;
        if (result.Capability?.Status != "experimental_unverified") {
            selectionStatus = "CLI unavailable";
            Notice(result.Capability?.Status == "unsupported_cli" ? "CLI lacks required controls." : "CLI unavailable.");
            return;
        }
        if (result.LoggedIn != true || (selectedProvider == "Codex" && result.AuthMode != "chatgpt")) {
            selectionStatus = "CLI unavailable";
            Notice(result.LoggedIn == false
                ? "CLI is logged out. Sign in separately, then select it again."
                : result.AuthMode == "api_key" && selectedProvider == "Codex"
                    ? "Codex requires a ChatGPT login; API key mode is unavailable."
                    : "CLI login status unavailable. Check it separately, then select it again.");
            return;
        }
        if (selectedProvider == "Codex") chat.Switch(new CodexSession(chosen, experimentalOptIn: true));
        else chat.Switch(new ClaudeCodeSession(chosen, experimentalOptIn: true));
        chat.Open(); provider = "EXPERIMENTAL " + selectedProvider.ToUpperInvariant(); cliSelectionPending = false; reply = "";
        Notice("CLI " + result.Capability.Version + ": billing and safety unverified.\nReview context before sharing.");
    }

    private static string Tail(string text) => text.Length <= 65 ? text : "…" + text.Substring(text.Length - 65);

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        PollPreflight();
        if (panel.IsMouseHovering) Main.LocalPlayer.mouseInterface = true;
        if (focused.Length != 0) PlayerInput.WritingText = true;
        chat.Drain(e => {
            if (e.Kind == "delta" || e.Kind == "completed") reply += e.Text;
            else if (e.Kind == "error") reply = e.Text;
            if (reply.Length > 240) reply = reply.Substring(reply.Length - 240);
        });
        status.SetText(provider + " | Context " + (chat.HasConsent ? "sharing on" : "sharing off") + (chat.IsBusy ? " | Replying" : "") + (string.IsNullOrEmpty(chat.LastError) ? "" : " | " + chat.LastError) + (string.IsNullOrEmpty(selectionStatus) ? "" : " | " + selectionStatus));
        response.SetText(reply.Length == 0 ? "Reply appears here." : reply);
    }
    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        if (focused.Length != 0) {
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();
            string value = Main.GetInputText(focused == "message" ? message : path);
            if (value.Length > 512) {
                int length = char.IsHighSurrogate(value[511]) && char.IsLowSurrogate(value[512]) ? 511 : 512;
                value = value.Substring(0, length);
            }
            if (focused == "message") message = value; else path = value;
            if (Main.inputTextEscape || Main.inputTextEnter) Blur();
        }
        messageField.SetText(message.Length == 0 && focused != "message" ? "Click to type message" : Tail(message) + (focused == "message" ? "|" : ""));
        pathField.SetText(path.Length == 0 && focused != "path" ? "Click to enter absolute provider CLI path" : Tail(path) + (focused == "path" ? "|" : ""));
        base.DrawSelf(spriteBatch);
    }

}
