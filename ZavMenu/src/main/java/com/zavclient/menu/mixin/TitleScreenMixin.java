package com.zavclient.menu.mixin;

import com.zavclient.menu.ZavMenuScreen;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.screen.Screen;
import net.minecraft.client.gui.screen.TitleScreen;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.text.Text;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;

@Mixin(TitleScreen.class)
public abstract class TitleScreenMixin extends Screen {
    protected TitleScreenMixin(Text title) {
        super(title);
    }

    @Inject(method = "init", at = @At("TAIL"))
    private void zav$addMenuButton(CallbackInfo ci) {
        addDrawableChild(ButtonWidget.builder(Text.literal("ZAV CLIENT"),
                button -> MinecraftClient.getInstance().setScreen(new ZavMenuScreen()))
                .dimensions(this.width - 116, 8, 108, 22)
                .build());
    }

}
