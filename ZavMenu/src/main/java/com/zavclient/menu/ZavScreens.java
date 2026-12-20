package com.zavclient.menu;

import net.minecraft.client.gui.screen.Screen;

public final class ZavScreens {
    private ZavScreens() {
    }

    // Every GUI screen gets the Zav wallpaper and button theme, including
    // options submenus and server add/edit/delete dialogs.
    public static boolean isStyled(Screen screen) {
        return screen != null;
    }
}
