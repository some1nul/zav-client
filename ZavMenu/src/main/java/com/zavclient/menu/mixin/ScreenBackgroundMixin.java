package com.zavclient.menu.mixin;

import com.zavclient.menu.ZavScreens;
import com.zavclient.menu.ZavTheme;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.Screen;
import net.minecraft.client.gui.screen.ingame.HandledScreen;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;

@Mixin(Screen.class)
public abstract class ScreenBackgroundMixin {
    @Inject(method = "renderBackground", at = @At("HEAD"), cancellable = true)
    private void zav$drawBackground(DrawContext context, int mouseX, int mouseY, float delta, CallbackInfo ci) {
        Object self = this;
        if (self instanceof Screen screen && ZavScreens.isStyled(screen)) {
            // Inventory and container screens keep the vanilla blurred world
            // behind them; only menus and dialogs get the Zav wallpaper.
            if (screen instanceof HandledScreen<?>) {
                return;
            }
            ZavTheme.drawBackground(context, screen.width, screen.height);
            ci.cancel();
        }
    }
}
