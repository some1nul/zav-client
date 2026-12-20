package com.zavclient.menu;

import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.util.Identifier;

public final class ZavTheme {
    public static final int PURPLE = 0xFF9D63FF;
    public static final int MUTED = 0xFFA6B1C6;
    private static final Identifier BACKGROUND = Identifier.of("zavmenu", "textures/zav_background.png");

    private ZavTheme() {
    }

    public static void drawBackground(DrawContext context, int width, int height) {
        // A fixed, non-animated Zav wallpaper; no panorama, blur, or shader pass.
        context.drawTexturedQuad(BACKGROUND, 0, 0, width, height, 0.0f, 1.0f, 0.0f, 1.0f);
        context.fill(0, 0, width, height, 0x33000000);
        context.fill(0, 0, width, 2, PURPLE);
        context.fill(0, height - 2, width, height, PURPLE);
        context.fill(0, 0, 4, height, PURPLE);
        context.fill(width - 4, 0, width, height, PURPLE);
    }

    public static void drawButton(DrawContext context, ButtonWidget button) {
        int x = button.getX();
        int y = button.getY();
        int width = button.getWidth();
        int height = button.getHeight();
        boolean hovered = button.isHovered() || button.isFocused();

        int background = !button.active ? 0xFF12151D : hovered ? 0xFF352552 : 0xFF1A1E2A;
        int border = hovered ? PURPLE : 0xFF4A5168;
        context.fill(x, y, x + width, y + height, background);
        context.fill(x, y, x + width, y + 1, border);
        context.fill(x, y + height - 1, x + width, y + height, border);
        context.fill(x, y, x + 1, y + height, border);
        context.fill(x + width - 1, y, x + width, y + height, border);
    }
}
