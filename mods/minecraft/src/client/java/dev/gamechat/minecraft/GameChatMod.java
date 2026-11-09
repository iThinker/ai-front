package dev.gamechat.minecraft;

import com.mojang.blaze3d.platform.InputConstants;
import net.fabricmc.api.ClientModInitializer;
import net.fabricmc.fabric.api.client.event.lifecycle.v1.ClientTickEvents;
import net.fabricmc.fabric.api.client.keybinding.v1.KeyBindingHelper;
import net.minecraft.client.KeyMapping;
import net.minecraft.client.Minecraft;
import net.minecraft.resources.Identifier;
import org.lwjgl.glfw.GLFW;

public final class GameChatMod implements ClientModInitializer {
    static boolean isPrivateSingleplayer(Minecraft client) {
        var server = client.getSingleplayerServer();
        return client.hasSingleplayerServer() && server != null && !server.isPublished();
    }
    public void onInitializeClient() {
        var category = KeyMapping.Category.register(Identifier.fromNamespaceAndPath("gamechat", "chat"));
        var key = KeyBindingHelper.registerKeyBinding(new KeyMapping("key.gamechat.open", InputConstants.Type.KEYSYM, GLFW.GLFW_KEY_F8, category));
        ClientTickEvents.END_CLIENT_TICK.register(client -> {
            while (key.consumeClick()) if (client.screen == null && client.player != null && isPrivateSingleplayer(client)) client.setScreen(new ChatScreen());
        });
    }
}
