package com.zavclient.menu.mixin;

import com.zavclient.menu.ZavScreens;
import com.zavclient.menu.ZavTheme;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.Screen;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.client.gui.widget.PressableWidget;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;

@Mixin(PressableWidget.class)
public abstract class ButtonWidgetMixin {
    @Inject(method = "drawButton", at = @At("HEAD"), cancellable = true)
    private void zav$drawButton(DrawContext context, CallbackInfo ci) {
        if (!isZavButton()) {
            return;
        }
        ZavTheme.drawButton(context, (ButtonWidget) (Object) this);
        ci.cancel();
    }

    private boolean isZavButton() {
        if (!((Object) this instanceof ButtonWidget)) {
            return false;
        }
        Screen screen = MinecraftClient.getInstance().currentScreen;
        return screen != null && ZavScreens.isStyled(screen);
    }
}
