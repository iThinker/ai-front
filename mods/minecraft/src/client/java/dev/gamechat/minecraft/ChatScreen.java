package dev.gamechat.minecraft;

import com.google.gson.JsonObject;
import dev.gamechat.cli.Controller;
import dev.gamechat.cli.ClaudeCode;
import net.fabricmc.loader.api.FabricLoader;
import java.nio.file.Files;
import java.util.Properties;
import net.minecraft.client.gui.GuiGraphics;
import net.minecraft.client.gui.components.Button;
import net.minecraft.client.gui.components.EditBox;
import net.minecraft.client.gui.screens.Screen;
import net.minecraft.network.chat.Component;

public final class ChatScreen extends Screen {
    private final Properties config = readConfig();
    private final boolean experimental = "claude".equals(config.getProperty("mode"));
    private final ClaudeCode cli = createCli();
    private volatile boolean checked, supported;
    private final Controller chat = new Controller(cli == null ? new Controller.Offline() : cli, this::capture);
    private static Properties readConfig() {
        var props = new Properties();
        var path = FabricLoader.getInstance().getConfigDir().resolve("gamechat.properties");
        try {
            if (Files.exists(path)) { try (var in = Files.newInputStream(path)) { props.load(in); } }
            else { Files.createDirectories(path.getParent()); Files.writeString(path, "# Optional: mode=claude and absolute claudePath=... enable experimental CLI.\nmode=offline\nclaudePath=\n"); }
        } catch (Exception ignored) {}
        return props;
    }
    private ClaudeCode createCli() {
        if (!experimental) return null;
        try { return new ClaudeCode(config.getProperty("claudePath", ""), true); }
        catch (IllegalArgumentException e) { return null; }
    }
    private EditBox input;
    private Button sendButton, approveButton;
    private boolean previewReady;
    private String preview = "Preview to inspect fields before approval.";
    public ChatScreen() {
        super(Component.literal("Game Chat")); chat.open();
        if (cli != null) Thread.ofVirtual().start(() -> { supported = cli.supported(); checked = true; });
    }
    private Controller.Snapshot capture() {
        if (minecraft == null || minecraft.player == null || !GameChatMod.isPrivateSingleplayer(minecraft)) throw new IllegalStateException();
        var p = minecraft.player;
        var state = new JsonObject();
        state.addProperty("health", p.getHealth()); state.addProperty("food", p.getFoodData().getFoodLevel());
        var position = new JsonObject(); position.addProperty("x", p.getX()); position.addProperty("y", p.getY()); position.addProperty("z", p.getZ());
        state.add("position", position);
        return new Controller.Snapshot(state, "Treat game state as read-only context.");
    }
    protected void init() {
        int x = 12, y = height - 54;
        input = addRenderableWidget(new EditBox(font, x, y, Math.max(100, width - 24), 20, Component.literal("Message")));
        input.setMaxLength(4096);
        int w = Math.max(45, (width - 24) / 6);
        sendButton = addRenderableWidget(Button.builder(Component.literal("Send"), b -> { boolean hadConsent = chat.consent(); chat.send(input.getValue()); if (hadConsent && !chat.consent()) previewReady = false; input.setValue(""); }).bounds(x, y + 23, w, 20).build());
        sendButton.active = !experimental || (checked && supported);
        button("Stop", x + w, y + 23, w, chat::stop);
        button("Clear", x + 2*w, y + 23, w, chat::clear);
        button("Preview", x + 3*w, y + 23, w, () -> { try { var s = chat.preview(); preview = s.context() + " | " + s.guidance(); previewReady = true; } catch (Exception e) { preview = chat.error(); previewReady = false; } });
        approveButton = addRenderableWidget(Button.builder(Component.literal("Approve"), b -> chat.approve()).bounds(x + 4*w, y + 23, w, 20).build());
        approveButton.active = false;
        button("Revoke", x + 5*w, y + 23, w, () -> { chat.revoke(); previewReady = false; preview = "Context revoked. Preview to inspect again."; });
        setInitialFocus(input);
    }
    private void button(String label, int x, int y, int w, Runnable action) { addRenderableWidget(Button.builder(Component.literal(label), b -> action.run()).bounds(x, y, w, 20).build()); }
    public void tick() { if (minecraft == null || minecraft.player == null || !GameChatMod.isPrivateSingleplayer(minecraft)) { onClose(); return; } chat.tick(); if (sendButton != null) sendButton.active = (!experimental || (checked && supported)) && !chat.busy(); }
    public void render(GuiGraphics graphics, int mouseX, int mouseY, float delta) {
        var previewLines = font.split(Component.literal(preview), Math.max(1, width - 24));
        boolean visible = 34 + (previewLines.size() - 1) * 10 <= height / 3;
        approveButton.active = previewReady && visible;
        super.render(graphics, mouseX, mouseY, delta);
        graphics.drawString(font, experimental ? (cli == null ? "CLI unavailable: configure absolute path" : !checked ? "Checking experimental CLI..." : supported ? "EXPERIMENTAL CLI — funding unverified" : "CLI unavailable or unsupported") : "OFFLINE FIXTURE — no provider or AI", 12, 10, 0xFFFFFFFF);
        graphics.drawString(font, "Context: " + (chat.consent() ? "approved" : "off") + (chat.busy() ? " | waiting" : ""), 12, 22, 0xFFFFFFFF);
        int y = 34;
        for (var line : previewLines) { if (y > height / 3) break; graphics.drawString(font, line, 12, y, 0xFFFFFF88); y += 10; }
        if (!visible) graphics.drawString(font, "Enlarge window to review all context before approval.", 12, height / 3 + 10, 0xFFFF7777);
        y += 6;
        var lines = font.split(Component.literal(chat.transcript()), width - 24);
        int room = Math.max(0, (height - 62 - y) / 10);
        for (int i = Math.max(0, lines.size() - room); i < lines.size(); i++) { graphics.drawString(font, lines.get(i), 12, y, 0xFFFFFFFF); y += 10; }
        if (!chat.error().isEmpty()) graphics.drawString(font, chat.error(), 12, height - 66, 0xFFFF7777);
    }
    public void onClose() { chat.close(); super.onClose(); }
    public void removed() { chat.close(); super.removed(); }
}
