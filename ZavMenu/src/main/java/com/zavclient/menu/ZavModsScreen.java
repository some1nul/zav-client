package com.zavclient.menu;

import java.util.Collection;
import net.fabricmc.loader.api.FabricLoader;
import net.fabricmc.loader.api.ModContainer;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.Screen;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.text.Text;

public final class ZavModsScreen extends Screen {
    private final Screen parent;
    private final Collection<ModContainer> mods = FabricLoader.getInstance().getAllMods();
    private final MinecraftClient client = MinecraftClient.getInstance();

    public ZavModsScreen(Screen parent) {
        super(Text.literal("Installed mods"));
        this.parent = parent;
    }

    @Override
    protected void init() {
        addDrawableChild(ButtonWidget.builder(Text.literal("Back"), button -> this.client.setScreen(this.parent))
                .dimensions(this.width / 2 - 100, this.height - 42, 200, 22)
                .build());
    }

    @Override
    public void render(DrawContext context, int mouseX, int mouseY, float delta) {
        renderBackground(context, mouseX, mouseY, delta);
        context.drawText(this.client.textRenderer, Text.literal("INSTALLED MODS"), this.width / 2, 24, 0x9d63ff, true);

        int y = 52;
        int maxRows = Math.max(1, (this.height - 112) / 18);
        int i = 0;
        for (ModContainer mod : this.mods) {
            if (i >= maxRows) {
                break;
            }
            String label = mod.getMetadata().getName() + "  -  " + mod.getMetadata().getVersion().getFriendlyString();
            context.drawText(this.client.textRenderer, Text.literal(label), this.width / 2, y, 0xe3e9f2, true);
            y += 18;
            ++i;
        }
        if (this.mods.size() > maxRows) {
            context.drawText(this.client.textRenderer,
                    Text.literal((this.mods.size() - maxRows) + " more mods are installed"),
                    this.width / 2, y + 3, 0xa6b1c6, true);
        }
        super.render(context, mouseX, mouseY, delta);
    }
}
