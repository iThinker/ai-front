using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GameChat.Cli;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.UI;

namespace GameChatTerraria;

internal sealed class ChatPanel : UIState
{
    private const string Guidance = "Help with Terraria using this partial state. Do not assume unlisted inventory. Give brief practical advice, do not perform actions, and respect the player's spoiler preference.";
    private readonly ShowcaseController chat;
    internal ChatPanel() => chat = new ShowcaseController(new OfflineFixture(), Capture, automaticContext: true);
    private UIPanel panel;
    private UIText status, notice, hint;
    private UITextPanel<string> messageField, pathField, sendButton, spoilerButton;
    private UIList content;
    private UIScrollbar scrollbar;
    private string message = "", path = "", focused = "", provider = "OFFLINE FIXTURE", selectedProvider = "Fixture", selectedPath = "", selectionStatus = "";
    private string conversation = "";
    private UIElement[] quickButtons, settingsButtons;
    private bool open, cliSelectionPending, advanced, spoilers, startupSelectionAttempted;
    private readonly Stopwatch waiting = new();
    private int waitingSecond = -1;
    private string displayedStatus = "", displayedHint = "";
    private float displayedWidth;
    private Task<(CliCapability Capability, bool? LoggedIn, string AuthMode)> preflight;
    private CancellationTokenSource preflightCancellation;

    public override void OnInitialize()
    {
        panel = new UIPanel();
        panel.Left.Set(20, 0); panel.Top.Set(50, 0);
        panel.Width.Set(-40, 1);
        panel.Height.Set(-100, 1); panel.MaxHeight.Set(720, 0);
        Append(panel);
        Label("Game Chat", 8, 0, 0.9f);
        hint = Label("", 155, 3, 0.55f);
        status = Label("", 8, 27, 0.65f);
        notice = Label("", 8, 49, 0.65f);
        content = new UIList();
        content.Left.Set(8, 0); content.Top.Set(75, 0); content.Width.Set(-35, 1); content.Height.Set(-265, 1);
        content.ManualSortMethod = _ => { };
        panel.Append(content);
        scrollbar = new UIScrollbar();
        scrollbar.Left.Set(-20, 1); scrollbar.Top.Set(75, 0); scrollbar.Height.Set(-265, 1);
        panel.Append(scrollbar); content.SetScrollbar(scrollbar);
        messageField = BottomButton("Click to type message", 8, -180, -16, 1, () => Focus("message"));
        sendButton = RowButton("Send", 0, 4, -140, Send);
        RowButton("Stop", 1, 4, -140, () => { chat.Stop(); waiting.Reset(); ShowConversation(); Focus("message"); });
        RowButton("Clear", 2, 4, -140, () => { chat.Clear(); waiting.Reset(); conversation = ""; ShowConversation(); Focus("message"); });
        RowButton("Close", 3, 4, -140, () => Terraria.ModLoader.ModContent.GetInstance<ChatSystem>().Close());
        RowButton("Codex", 0, 5, -100, () => UseCli("Codex"));
        RowButton("Antigravity", 1, 5, -100, () => UseCli("Antigravity"));
        RowButton("Copilot", 2, 5, -100, () => UseCli("Copilot"));
        RowButton("Settings", 3, 5, -100, ToggleAdvanced);
        spoilerButton = RowButton("Spoilers: off", 4, 5, -100, () => { spoilers = !spoilers; Focus("message"); });
        pathField = BottomButton("CLI path", 8, -67, -16, 1, () => Focus("path"));
        quickButtons = new UIElement[] {
            RowButton("What next?", 0, 3, -60, () => Quick("What should I do next?")),
            RowButton("Improve gear", 1, 3, -60, () => Quick("How can I improve my gear?")),
            RowButton("Explain biome", 2, 3, -60, () => Quick("What should I know about this biome?")) };
        settingsButtons = new UIElement[] { pathField, RowButton("Claude", 0, 3, -32, () => UseCli("Claude")), RowButton("Fixture", 1, 3, -32, UseFixture) };
        foreach (var button in settingsButtons) panel.RemoveChild(button);
    }

    private UIText Label(string text, float x, float y, float scale)
    {
        var label = new UIText(text, scale); label.Left.Set(x, 0); label.Top.Set(y, 0); panel.Append(label); return label;
    }
    private UITextPanel<string> RowButton(string text, int index, int count, float y, Action action)
    {
        var button = BottomButton(text, 0, y, -6, 1f / count, action);
        button.Left.Set(3, (float)index / count);
        return button;
    }
    private UITextPanel<string> BottomButton(string text, float x, float y, float width, float widthPercent, Action action)
    {
        var button = new UITextPanel<string>(text, 0.55f);
        button.Left.Set(x, x < 0 ? 1 : 0); button.Top.Set(y, 1); button.Width.Set(width, widthPercent); button.Height.Set(32, 0);
        button.OnLeftClick += (_, _) => { if (focused == "path") SavePath(); Blur(); action(); };
        panel.Append(button); return button;
    }
    private ContextSnapshot Capture()
    {
        var p = Main.LocalPlayer;
        string Item(Item item) => item == null || item.IsAir ? "empty" : item.Name;
        return new ContextSnapshot(JsonSerializer.Serialize(new {
            game = "Terraria", gameVersion = Main.versionNumber, spoilersAllowed = spoilers, health = p.statLife, healthMax = p.statLifeMax2, mana = p.statMana, manaMax = p.statManaMax2,
            biome = new { forest = p.ZoneOverworldHeight && !p.ZoneCorrupt && !p.ZoneCrimson && !p.ZoneHallow && !p.ZoneJungle && !p.ZoneSnow && !p.ZoneDesert, corruption = p.ZoneCorrupt, crimson = p.ZoneCrimson, hallow = p.ZoneHallow, jungle = p.ZoneJungle, snow = p.ZoneSnow, desert = p.ZoneDesert, dungeon = p.ZoneDungeon },
            depth = p.ZoneUnderworldHeight ? "underworld" : p.ZoneRockLayerHeight ? "cavern" : p.ZoneDirtLayerHeight ? "underground" : p.ZoneSkyHeight ? "space" : "surface",
            daytime = Main.dayTime, difficulty = Main.masterMode ? "master" : Main.expertMode ? "expert" : "classic",
            heldItem = Item(p.HeldItem), hotbar = p.inventory.Take(10).Select(Item).ToArray(), equipment = p.armor.Take(10).Select(Item).ToArray(),
            progression = new { hardmode = Main.hardMode, eye = NPC.downedBoss1, evilBoss = NPC.downedBoss2, skeletron = NPC.downedBoss3, wallOfFlesh = Main.hardMode }
        }), Guidance);
    }
    internal void Open()
    {
        chat.Open(); open = true; conversation = ""; LoadPath();
        var last = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>().LastProvider;
        var retry = cliSelectionPending ? selectedProvider : !startupSelectionAttempted ? last : "";
        if (retry == "Codex" || retry == "Antigravity" || retry == "Copilot" || retry == "Claude") {
            startupSelectionAttempted = true; UseCli(retry);
        } else { startupSelectionAttempted = true; ContextNotice(); }
        ShowConversation(); Focus("message");
    }
    private void ContextNotice() => Notice(chat.LastError.Length == 0 ? "Game context is shared automatically when you send." : chat.LastError);
    internal void Close() { open = false; CancelPreflight(); chat.Close(); waiting.Reset(); Blur(); conversation = ""; }
    private void Notice(string text) => notice.SetText(text);
    private void Focus(string field) { focused = field; Main.clrInput(); PlayerInput.WritingText = true; }
    private void Blur() { if (focused.Length != 0) PlayerInput.WritingText = false; focused = ""; }
    private void ShowText(string text, bool reset = false)
    {
        float position = reset ? 0 : content.ViewPosition;
        bool follow = !reset && scrollbar.ViewPosition + scrollbar.ViewSize + 1 >= scrollbar.MaxViewSize;
        content.Clear();
        var lines = new List<UIElement>();
        foreach (var line in text.Replace("\r", "").Split('\n')) {
            if (line.Length == 0) { lines.Add(Line(" ")); continue; }
            float width = Math.Max(content.GetInnerDimensions().Width - 8, 50);
            for (int i = 0; i < line.Length;) {
                int remaining = line.Length - i;
                int low = 1, high = 1;
                while (high < remaining && FontAssets.MouseText.Value.MeasureString(line.Substring(i, high)).X * 0.7f <= width) {
                    low = high;
                    high = Math.Min(remaining, high * 2);
                }
                while (low < high) {
                    int middle = low + (high - low + 1) / 2;
                    if (FontAssets.MouseText.Value.MeasureString(line.Substring(i, middle)).X * 0.7f <= width) low = middle;
                    else high = middle - 1;
                }
                int length = low;
                if (i + length < line.Length) {
                    int space = line.LastIndexOf(' ', i + length - 1, length);
                    if (space > i) length = space - i + 1;
                }
                if (i + length < line.Length && char.IsHighSurrogate(line[i + length - 1]) && char.IsLowSurrogate(line[i + length])) length = length == 1 ? 2 : length - 1;
                lines.Add(Line(line.Substring(i, length))); i += length;
            }
        }
        content.AddRange(lines);
        content.ViewPosition = follow ? scrollbar.MaxViewSize : position;
    }
    private static UIElement Line(string line) { var text = new UIText(line, 0.7f); text.Height.Set(21, 0); return text; }
    private void ShowConversation()
    {
        string text = conversation.Length == 0 ? "Ask a question to start chatting." : conversation;
        if (chat.IsBusy) text += "\nThinking" + new string('.', (int)(waiting.Elapsed.TotalSeconds % 3) + 1) + " " + (int)waiting.Elapsed.TotalSeconds + "s";
        ShowText(text);
    }
    private void Quick(string text) { message = text; Focus("message"); }
    private void Send()
    {
        if (cliSelectionPending) { Notice("Select an available provider or the offline fixture."); Focus("message"); return; }
        string sent = message + (spoilers ? "\nSpoilers are welcome." : "\nAvoid spoilers beyond my current progression.");
        bool sentOk = !string.IsNullOrWhiteSpace(message) && chat.Send(sent);
        if (sentOk) { conversation += (conversation.Length == 0 ? "" : "\n\n") + "You: " + message + "\nAssistant: "; message = ""; waiting.Restart(); waitingSecond = -1; ShowConversation(); }
        else Notice(chat.IsBusy ? "A reply is already in progress." : chat.LastError.Length > 0 ? chat.LastError : "Enter a message first.");
        Focus("message");
    }
    private void ToggleAdvanced() { SetAdvanced(!advanced); Focus("message"); }
    private void SetAdvanced(bool value) { advanced = value; foreach (var button in advanced ? quickButtons : settingsButtons) panel.RemoveChild(button); foreach (var button in advanced ? settingsButtons : quickButtons) panel.Append(button); Notice(advanced ? "Settings: edit the selected provider path; Claude and fixture are below." : "Choose a provider and ask a question."); }
    private void LoadPath() { var config = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>(); path = selectedProvider switch { "Claude" => config.ClaudeExecutablePath, "Antigravity" => config.AntigravityExecutablePath, "Copilot" => config.CopilotExecutablePath, _ => config.CodexExecutablePath } ?? ""; }
    private void UseFixture() { RememberProvider("Fixture"); CancelPreflight(); selectionStatus = ""; chat.Switch(new OfflineFixture()); chat.Open(); provider = "OFFLINE FIXTURE"; selectedProvider = "Fixture"; cliSelectionPending = false; conversation = ""; ShowConversation(); ContextNotice(); Focus("message"); }
    private void UseCli(string choice)
    {
        CancelPreflight(); cliSelectionPending = true; selectedProvider = choice; LoadPath(); selectionStatus = choice + " unavailable";
        chat.Switch(new OfflineFixture()); chat.Open(); provider = "NO PROVIDER"; conversation = ""; ShowConversation();
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path)) { Notice("Set an existing absolute " + choice + " CLI path in settings."); SetAdvanced(true); Focus("path"); return; }
        selectedPath = path; preflightCancellation = new CancellationTokenSource(); var token = preflightCancellation.Token; var chosen = selectedPath;
        Notice("Checking " + choice + "..."); selectionStatus = "Checking CLI...";
        preflight = Task.Run(async () => {
            if (choice == "Codex") { var r = await CodexReadinessCheck.CheckAsync(chosen, token); return (r.Capability, r.LoggedIn, r.AuthMode); }
            if (choice == "Claude") { var r = await ClaudeReadinessCheck.CheckAsync(chosen, token); return (r.Capability, r.LoggedIn, r.AuthMode); }
            if (choice == "Antigravity") return (await new AntigravitySession(chosen, experimentalOptIn: true).CheckAsync(token), (bool?)null, "");
            return (await new CopilotSession(chosen, experimentalOptIn: true).CheckAsync(token), (bool?)null, "");
        });
        Focus("message");
    }
    private void CancelPreflight()
    {
        var source = preflightCancellation; var task = preflight; preflight = null; preflightCancellation = null;
        if (source == null) return; source.Cancel(); if (task == null || task.IsCompleted) source.Dispose(); else _ = task.ContinueWith(_ => source.Dispose(), TaskScheduler.Default);
    }
    private void PollPreflight()
    {
        if (preflight == null || !preflight.IsCompleted) return;
        var result = preflight.IsCompletedSuccessfully ? preflight.Result : default; var chosen = selectedPath; CancelPreflight(); selectionStatus = "";
        if (!open) return;
        if (result.Capability?.Status != "experimental_unverified") { selectionStatus = "CLI unavailable"; Notice(CapabilityMessage(result.Capability?.Status)); return; }
        if ((selectedProvider == "Codex" || selectedProvider == "Claude") && (result.LoggedIn != true || (selectedProvider == "Codex" && result.AuthMode != "chatgpt"))) { selectionStatus = "CLI unavailable"; Notice("Eligible CLI login unavailable. Sign in separately and select it again."); return; }
        IChatSession session = selectedProvider switch { "Codex" => new CodexSession(chosen, experimentalOptIn: true), "Claude" => new ClaudeCodeSession(chosen, experimentalOptIn: true), "Antigravity" => new AntigravitySession(chosen, experimentalOptIn: true), "Copilot" => new CopilotSession(chosen, experimentalOptIn: true), _ => throw new InvalidOperationException() };
        chat.Switch(session); chat.Open(); provider = "EXPERIMENTAL " + selectedProvider.ToUpperInvariant(); cliSelectionPending = false;
        RememberProvider(selectedProvider); ContextNotice(); Focus("message");
    }
    private static string CapabilityMessage(string status) => status switch {
        "unsupported_cli" => "This CLI version lacks required controls. Update or select another provider.",
        "invalid_cli_version" => "The CLI returned an invalid version. Check the selected executable.",
        "cli_help_failed" => "The CLI could not report its supported controls. Check its installation.",
        "cli_timed_out" => "The CLI check timed out. Try selecting the provider again.",
        "cli_not_found" => "The CLI executable was not found. Check its path and installation.",
        "cli_start_failed" => "The CLI could not start. Check its path and permissions.",
        _ => "CLI is unavailable or lacks required controls."
    };
    private static void RememberProvider(string choice) { var config = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>(); if (config.LastProvider == choice) return; config.LastProvider = choice; config.SaveChanges(); }
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime); PollPreflight();
        if (panel.IsMouseHovering) { Main.LocalPlayer.mouseInterface = true; PlayerInput.LockVanillaMouseScroll("GameChatTerraria"); }
        if (focused.Length != 0) PlayerInput.WritingText = true;
        bool dirty = false;
        chat.Drain(e => { if (e.Kind == "delta" || e.Kind == "completed") { conversation += e.Text; dirty = true; } else if (e.Kind == "error") { conversation += "[Request failed. Check the client sign-in and allowance, then retry.]"; dirty = true; } });
        int second = (int)waiting.Elapsed.TotalSeconds;
        if (!chat.IsBusy && waiting.IsRunning) { waiting.Reset(); dirty = true; }
        if (chat.IsBusy && second != waitingSecond) { waitingSecond = second; dirty = true; }
        float width = content.GetInnerDimensions().Width;
        if (Math.Abs(width - displayedWidth) > 1) { displayedWidth = width; dirty = true; }
        if (dirty) ShowConversation();
        string currentStatus = provider + (chat.IsBusy ? " | Replying" : "") + (selectionStatus.Length == 0 ? "" : " | " + selectionStatus);
        if (currentStatus != displayedStatus) { displayedStatus = currentStatus; status.SetText(currentStatus); }
        string currentHint = "Enter: send  ·  Esc: close" + (Terraria.ModLoader.ModContent.GetInstance<ChatSystem>().IsGamePaused ? "  ·  Game paused" : "");
        if (currentHint != displayedHint) { displayedHint = currentHint; hint.SetText(currentHint); }
        sendButton.IgnoresMouseInteraction = chat.IsBusy || cliSelectionPending;
        sendButton.SetText(chat.IsBusy ? "Thinking..." : "Send"); spoilerButton.SetText(spoilers ? "Spoilers: on" : "Spoilers: off");
        pathField.IgnoresMouseInteraction = !advanced; pathField.SetText(advanced ? (path.Length == 0 ? "Enter selected CLI path" : Tail(path, Math.Clamp((int)(panel.GetInnerDimensions().Width / 9), 15, 70))) + (focused == "path" ? "|" : "") : "");
    }
    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        if (focused.Length != 0) {
            PlayerInput.WritingText = true; Main.instance.HandleIME(); string value = Main.GetInputText(focused == "message" ? message : path);
            if (value.Length > 512) { int length = char.IsHighSurrogate(value[511]) && char.IsLowSurrogate(value[512]) ? 511 : 512; value = value.Substring(0, length); }
            if (focused == "message") message = value; else path = value;
            if (Main.inputTextEscape) { if (focused == "path") Focus("message"); else Terraria.ModLoader.ModContent.GetInstance<ChatSystem>().Close(); }
            else if (Main.inputTextEnter) { if (focused == "message") Send(); else { SavePath(); Focus("message"); } }
        }
        messageField.SetText(message.Length == 0 && focused != "message" ? "Click to type message" : (message.Length > 65 ? "…" + message.Substring(message.Length - 65) : message) + (focused == "message" ? "|" : ""));
        base.DrawSelf(spriteBatch);
    }
    private static string Tail(string value, int length) => value.Length <= length ? value : "…" + value.Substring(value.Length - length);
    private void SavePath()
    {
        var config = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>();
        switch (selectedProvider) { case "Claude": config.ClaudeExecutablePath = path; break; case "Antigravity": config.AntigravityExecutablePath = path; break; case "Copilot": config.CopilotExecutablePath = path; break; default: config.CodexExecutablePath = path; break; }
        config.SaveChanges();
        Notice("Path saved. Select the provider to check it.");
    }
}
