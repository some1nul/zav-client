package com.zavclient.menu.mixin;

import net.minecraft.client.option.CloudRenderMode;
import net.minecraft.client.option.GameOptions;
import net.minecraft.client.option.SimpleOption;
import net.minecraft.particle.ParticlesMode;
import org.spongepowered.asm.mixin.Mixin;
import org.spongepowered.asm.mixin.gen.Accessor;

@Mixin(GameOptions.class)
public interface GameOptionsAccessor {
    @Accessor("maxFps")
    SimpleOption<Integer> zav$maxFps();

    @Accessor("viewDistance")
    SimpleOption<Integer> zav$viewDistance();

    @Accessor("simulationDistance")
    SimpleOption<Integer> zav$simulationDistance();

    @Accessor("gamma")
    SimpleOption<Double> zav$gamma();

    @Accessor("fov")
    SimpleOption<Integer> zav$fov();

    @Accessor("cloudRenderMode")
    SimpleOption<CloudRenderMode> zav$cloudRenderMode();

    @Accessor("particles")
    SimpleOption<ParticlesMode> zav$particles();

    @Accessor("entityShadows")
    SimpleOption<Boolean> zav$entityShadows();

    @Accessor("mipmapLevels")
    SimpleOption<Integer> zav$mipmapLevels();

    @Accessor("biomeBlendRadius")
    SimpleOption<Integer> zav$biomeBlendRadius();
}
