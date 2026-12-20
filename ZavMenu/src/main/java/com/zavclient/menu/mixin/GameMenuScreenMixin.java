package com.zavclient.menu.mixin;

import com.zavclient.menu.ZavMenuScreen;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.screen.GameMenuScreen;
import net.minecraft.client.gui.screen.Screen;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.text.Text;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;

@Mixin(GameMenuScreen.class)
public abstract class GameMenuScreenMixin extends Screen {
    protected GameMenuScreenMixin(Text title) {
        super(title);
    }

    @Inject(method = "initWidgets", at = @At("TAIL"))
    private void zav$addMenuButton(CallbackInfo ci) {
        addDrawableChild(ButtonWidget.builder(Text.literal("ZAV CLIENT"),
                button -> MinecraftClient.getInstance().setScreen(new ZavMenuScreen((Screen) (Object) this)))
                .dimensions(this.width - 116, 8, 108, 22)
                .build());
    }

}
