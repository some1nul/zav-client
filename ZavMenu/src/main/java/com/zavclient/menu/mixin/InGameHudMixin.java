package com.zavclient.menu.mixin;

import com.zavclient.menu.CpsTracker;
import com.zavclient.menu.ZavState;
import com.zavclient.menu.ZavTheme;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.hud.InGameHud;
import net.minecraft.client.render.RenderTickCounter;
import net.minecraft.text.Text;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;

@Mixin(InGameHud.class)
public abstract class InGameHudMixin {
    @Inject(method = "render", at = @At("HEAD"), cancellable = true)
    private void zav$hideHud(DrawContext context, RenderTickCounter tickCounter, CallbackInfo ci) {
        if (!ZavState.showHud) {
            zav$drawOverlays(context);
            ci.cancel();
        }
    }

    @Inject(method = "render", at = @At("RETURN"))
    private void zav$drawOverlay(DrawContext context, RenderTickCounter tickCounter, CallbackInfo ci) {
        if (ZavState.showHud) {
            zav$drawOverlays(context);
        }
    }

    private void zav$drawOverlays(DrawContext context) {
        MinecraftClient client = MinecraftClient.getInstance();
        if (ZavState.showFps) {
            int fps = ((MinecraftClientAccessor) client).zav$getCurrentFps();
            context.drawText(client.textRenderer, Text.literal("ZAV " + fps + " FPS"), 6, 6, 0x9dff72, true);
        }
        if (ZavState.showCps) {
            String cps = "LMB " + CpsTracker.left() + "   RMB " + CpsTracker.right() + " CPS";
            context.drawText(client.textRenderer, Text.literal(cps), 6, ZavState.showFps ? 18 : 6, ZavTheme.PURPLE, true);
        }
    }
}
