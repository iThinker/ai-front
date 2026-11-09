using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GameChat.Cli;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.UI;

namespace GameChatTerraria;

internal sealed class ChatPanel : UIState
{
    private const string Guidance = "Help with Terraria using this partial state. Do not assume unlisted inventory. Give brief practical advice, do not perform actions, and respect the player's spoiler preference.";
    private readonly ShowcaseController chat;
    internal ChatPanel() => chat = new ShowcaseController(new OfflineFixture(), Capture);
    private UIPanel panel;
    private UIText status, notice;
    private UITextPanel<string> messageField, pathField, sharingButton, spoilerButton;
    private UIList content;
    private UIScrollbar scrollbar;
    private string message = "", path = "", focused = "", provider = "OFFLINE FIXTURE", selectedProvider = "Fixture", selectedPath = "", selectionStatus = "";
    private string conversation = "";
    private UIElement[] quickButtons, settingsButtons;
    private readonly Dictionary<string, string> approvals = new();
    private bool open, previewVisible, cliSelectionPending, advanced, spoilers, startupSelectionAttempted;
    private Task<(CliCapability Capability, bool? LoggedIn, string AuthMode)> preflight;
    private CancellationTokenSource preflightCancellation;

    public override void OnInitialize()
    {
        panel = new UIPanel();
        panel.Left.Set(20, 0); panel.Top.Set(50, 0);
        panel.Width.Set(-40, 1); panel.MaxWidth.Set(760, 0);
        panel.Height.Set(-100, 1); panel.MaxHeight.Set(720, 0);
        Append(panel);
        Label("Game Chat", 8, 0, 0.9f);
        Label("Enter: send  ·  Esc: close  ·  World keeps running", 155, 3, 0.55f);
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
        RowButton("Send", 0, 6, -140, Send);
        RowButton("Stop", 1, 6, -140, () => { chat.Stop(); Focus("message"); });
        RowButton("Clear", 2, 6, -140, () => { chat.Clear(); conversation = ""; ShowConversation(); Focus("message"); });
        sharingButton = RowButton("Share: off", 3, 6, -140, ToggleSharing);
        RowButton("View JSON", 4, 6, -140, Review);
        RowButton("Close", 5, 6, -140, () => Terraria.ModLoader.ModContent.GetInstance<ChatSystem>().Close());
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
        chat.Open(); open = true; conversation = ""; previewVisible = false; LoadPath();
        var last = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>().LastProvider;
        var retry = cliSelectionPending ? selectedProvider : !startupSelectionAttempted ? last : "";
        if (retry == "Codex" || retry == "Antigravity" || retry == "Copilot" || retry == "Claude") {
            startupSelectionAttempted = true; UseCli(retry);
        } else { startupSelectionAttempted = true; CaptureAndRestore(); }
        ShowConversation(); Focus("message");
    }
    private void CaptureAndRestore()
    {
        try {
            chat.Preview();
            approvals.TryGetValue(selectedProvider, out var fingerprint);
            fingerprint ??= GetApproval();
            bool restored = chat.RestoreConsent(fingerprint);
            if (!restored && !string.IsNullOrEmpty(fingerprint)) SetApproval("");
            Notice(restored ? "Approved context captured locally and ready to share." : "Context captured locally. Select Share to review it.");
        } catch { SetApproval(""); Notice("Unable to capture context."); }
    }
    internal void Close() { open = false; CancelPreflight(); chat.Close(); Blur(); conversation = ""; }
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
            int columns = Math.Clamp((int)(panel.GetInnerDimensions().Width / 13), 12, 48);
            for (int i = 0; i < line.Length;) {
                int length = Math.Min(columns, line.Length - i);
                if (i + length < line.Length) {
                    int space = line.LastIndexOf(' ', i + length - 1, length);
                    if (space > i) length = space - i + 1;
                }
                if (i + length < line.Length && char.IsHighSurrogate(line[i + length - 1]) && char.IsLowSurrogate(line[i + length])) length--;
                lines.Add(Line(line.Substring(i, length))); i += length;
            }
        }
        content.AddRange(lines);
        content.ViewPosition = follow ? scrollbar.MaxViewSize : position;
    }
    private static UIElement Line(string line) { var text = new UIText(line, 0.7f); text.Height.Set(21, 0); return text; }
    private void ShowConversation() { previewVisible = false; ShowText(conversation.Length == 0 ? "Ask a question to start chatting." : conversation); }
    private void Review()
    {
        try { bool hadConsent = chat.HasConsent; var snapshot = chat.Preview(); if (hadConsent && !chat.HasConsent) SetApproval(""); using var document = JsonDocument.Parse(snapshot.Json); previewVisible = true; ShowText(JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true }) + "\n\nGuidance: " + snapshot.Guidance, reset: true); Notice("Review all JSON and guidance, then select Share to approve."); }
        catch { SetApproval(""); previewVisible = false; Notice("Unable to capture context. Sharing is off."); }
        Focus("message");
    }
    private void ToggleSharing()
    {
        if (chat.HasConsent) { SetApproval(""); chat.Revoke(); Notice("Context sharing is off."); ShowConversation(); }
        else if (!previewVisible) Review();
        else if (scrollbar.ViewPosition + scrollbar.ViewSize + 1 < scrollbar.MaxViewSize) Notice("Scroll to the end before approving context sharing.");
        else if (chat.Approve()) { SetApproval(chat.PreviewFingerprint); Notice("Context sharing is on. Fresh game state is attached to each message."); ShowConversation(); }
        Focus("message");
    }
    private void Quick(string text) { message = text; Focus("message"); }
    private void Send()
    {
        if (cliSelectionPending) { Notice("Select an available provider or the offline fixture."); Focus("message"); return; }
        string sent = message + (spoilers ? "\nSpoilers are welcome." : "\nAvoid spoilers beyond my current progression.");
        bool hadConsent = chat.HasConsent;
        bool sentOk = !string.IsNullOrWhiteSpace(message) && chat.Send(sent);
        if (hadConsent && !chat.HasConsent) SetApproval("");
        if (sentOk) { conversation += (conversation.Length == 0 ? "" : "\n\n") + "You: " + message + "\nAssistant: "; message = ""; ShowConversation(); }
        else Notice(chat.IsBusy ? "A reply is already in progress." : chat.LastError.Length > 0 ? chat.LastError : "Enter a message first.");
        Focus("message");
    }
    private void ToggleAdvanced() { SetAdvanced(!advanced); Focus("message"); }
    private void SetAdvanced(bool value) { advanced = value; foreach (var button in advanced ? quickButtons : settingsButtons) panel.RemoveChild(button); foreach (var button in advanced ? settingsButtons : quickButtons) panel.Append(button); Notice(advanced ? "Settings: edit the selected provider path; Claude and fixture are below." : "Choose a provider and ask a question."); }
    private void LoadPath() { var config = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>(); path = selectedProvider switch { "Claude" => config.ClaudeExecutablePath, "Antigravity" => config.AntigravityExecutablePath, "Copilot" => config.CopilotExecutablePath, _ => config.CodexExecutablePath } ?? ""; }
    private void UseFixture() { RememberProvider("Fixture"); CancelPreflight(); chat.Switch(new OfflineFixture()); chat.Open(); provider = "OFFLINE FIXTURE"; selectedProvider = "Fixture"; cliSelectionPending = false; conversation = ""; ShowConversation(); Notice("Offline fixture selected. Context sharing is off."); Focus("message"); }
    private void UseCli(string choice)
    {
        CancelPreflight(); cliSelectionPending = true; selectedProvider = choice; LoadPath(); selectionStatus = choice + " unavailable";
        chat.Switch(new OfflineFixture()); chat.Open(); provider = "NO PROVIDER"; conversation = ""; ShowConversation();
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path)) { Notice("Set an existing absolute " + choice + " CLI path in settings."); SetAdvanced(true); Focus("path"); return; }
        selectedPath = path; preflightCancellation = new CancellationTokenSource(); var token = preflightCancellation.Token; var chosen = selectedPath;
        Notice("Checking " + choice + "; context sharing is off."); selectionStatus = "Checking CLI...";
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
        if (result.Capability?.Status != "experimental_unverified") { selectionStatus = "CLI unavailable"; Notice("CLI is unavailable or lacks required controls."); return; }
        if ((selectedProvider == "Codex" || selectedProvider == "Claude") && (result.LoggedIn != true || (selectedProvider == "Codex" && result.AuthMode != "chatgpt"))) { selectionStatus = "CLI unavailable"; Notice("Eligible CLI login unavailable. Sign in separately and select it again."); return; }
        IChatSession session = selectedProvider switch { "Codex" => new CodexSession(chosen, experimentalOptIn: true), "Claude" => new ClaudeCodeSession(chosen, experimentalOptIn: true), "Antigravity" => new AntigravitySession(chosen, experimentalOptIn: true), "Copilot" => new CopilotSession(chosen, experimentalOptIn: true), _ => throw new InvalidOperationException() };
        chat.Switch(session); chat.Open(); provider = "EXPERIMENTAL " + selectedProvider.ToUpperInvariant(); cliSelectionPending = false;
        RememberProvider(selectedProvider); CaptureAndRestore(); Focus("message");
    }
    private static void RememberProvider(string choice) { var config = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>(); if (config.LastProvider == choice) return; config.LastProvider = choice; config.SaveChanges(); }
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime); PollPreflight();
        if (panel.IsMouseHovering) { Main.LocalPlayer.mouseInterface = true; PlayerInput.LockVanillaMouseScroll("GameChatTerraria"); }
        if (focused.Length != 0) PlayerInput.WritingText = true;
        bool dirty = false;
        chat.Drain(e => { if (e.Kind == "delta" || e.Kind == "completed") { conversation += e.Text; dirty = true; } else if (e.Kind == "error") { conversation += "[Request failed. Check the client sign-in and allowance, then retry.]"; dirty = true; } });
        if (dirty && !previewVisible) ShowText(conversation);
        status.SetText(provider + (chat.IsBusy ? " | Replying" : "") + (selectionStatus.Length == 0 ? "" : " | " + selectionStatus));
        sharingButton.SetText(chat.HasConsent ? "Share: on" : "Share: off"); spoilerButton.SetText(spoilers ? "Spoilers: on" : "Spoilers: off");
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
    private string GetApproval()
    {
        var config = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>();
        return selectedProvider switch { "Codex" => config.CodexApprovedContextFingerprint, "Antigravity" => config.AntigravityApprovedContextFingerprint, "Copilot" => config.CopilotApprovedContextFingerprint, "Claude" => config.ClaudeApprovedContextFingerprint, _ => config.FixtureApprovedContextFingerprint } ?? "";
    }
    private void SetApproval(string fingerprint)
    {
        fingerprint ??= "";
        if (fingerprint.Length == 0) approvals.Remove(selectedProvider); else approvals[selectedProvider] = fingerprint;
        var config = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>();
        if (GetApproval() == fingerprint) return;
        switch (selectedProvider) { case "Codex": config.CodexApprovedContextFingerprint = fingerprint; break; case "Antigravity": config.AntigravityApprovedContextFingerprint = fingerprint; break; case "Copilot": config.CopilotApprovedContextFingerprint = fingerprint; break; case "Claude": config.ClaudeApprovedContextFingerprint = fingerprint; break; default: config.FixtureApprovedContextFingerprint = fingerprint; break; }
        config.SaveChanges();
    }
    private void SavePath()
    {
        var config = Terraria.ModLoader.ModContent.GetInstance<ClientConfig>();
        switch (selectedProvider) { case "Claude": config.ClaudeExecutablePath = path; break; case "Antigravity": config.AntigravityExecutablePath = path; break; case "Copilot": config.CopilotExecutablePath = path; break; default: config.CodexExecutablePath = path; break; }
        config.SaveChanges();
        Notice("Path saved. Select the provider to check it.");
    }
}
