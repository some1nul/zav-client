package com.zavclient.menu.mixin;

import com.zavclient.menu.ZavTheme;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.TitleScreen;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Redirect;

@Mixin(TitleScreen.class)
public abstract class TitleScreenBackgroundMixin {
    // TitleScreen draws the vanilla panorama directly in render() and its
    // renderBackground() override is empty. Replace that specific call.
    @Redirect(method = "render", at = @At(value = "INVOKE",
            target = "Lnet/minecraft/client/gui/screen/TitleScreen;renderPanoramaBackground(Lnet/minecraft/client/gui/DrawContext;F)V"))
    private void zav$drawStaticTitleBackground(TitleScreen screen, DrawContext context, float delta) {
        ZavTheme.drawBackground(context, screen.width, screen.height);
    }
}
