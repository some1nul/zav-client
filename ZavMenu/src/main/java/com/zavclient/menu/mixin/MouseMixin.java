package com.zavclient.menu.mixin;

import com.zavclient.menu.CpsTracker;
import net.minecraft.client.input.MouseInput;
import net.minecraft.client.Mouse;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.injection.At;
import org.spongepowered.asm.mixin.injection.Inject;
import org.spongepowered.asm.mixin.injection.callback.CallbackInfo;

@Mixin(Mouse.class)
public abstract class MouseMixin {
    @Inject(method = "onMouseButton", at = @At("HEAD"))
    private void zav$trackCps(long window, MouseInput input, int action, CallbackInfo ci) {
        CpsTracker.record(input.button(), action);
    }
}
