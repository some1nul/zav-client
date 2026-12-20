package com.zavclient.menu;

import com.zavclient.menu.mixin.GameOptionsAccessor;
import com.zavclient.menu.CpsTracker;
import net.minecraft.client.MinecraftClient;
import net.minecraft.client.gui.DrawContext;
import net.minecraft.client.gui.screen.Screen;
import net.minecraft.client.gui.screen.TitleScreen;
import net.minecraft.client.gui.widget.ButtonWidget;
import net.minecraft.client.option.GameOptions;
import net.minecraft.text.Text;

public final class ZavMenuScreen extends Screen {
    private static final int[] FPS_STEPS = { 60, 120, 144, 240, 260 };
    private static final int[] VIEW_STEPS = { 4, 6, 8, 12, 16 };
    private static final int[] SIM_STEPS = { 5, 6, 8, 12 };

    private final Screen parent;
    private final MinecraftClient client = MinecraftClient.getInstance();

    public ZavMenuScreen(Screen parent) {
        super(Text.literal("Zav Client"));
        this.parent = parent;
        ZavState.fullbright = options().zav$gamma().getValue() >= 0.9;
        int fov = options().zav$fov().getValue();
        if (fov < 50) {
            ZavState.zoom = true;
        } else {
            ZavState.normalFov = fov;
        }
    }

    public ZavMenuScreen() {
        this(null);
    }

    @Override
    protected void init() {
        int x = this.width / 2 - 120;
        int y = this.height / 4 + 14;

        addButton("FPS: " + fpsLabel(), x, y, 240, this::cycleFpsLimit);
        addButton("RENDER DISTANCE: " + options().zav$viewDistance().getValue(), x, y + 26, 240, this::cycleRenderDistance);
        addButton("SIMULATION: " + options().zav$simulationDistance().getValue(), x, y + 52, 240, this::cycleSimulationDistance);
        addButton("FPS COUNTER: " + onOff(ZavState.showFps), x, y + 78, 240, this::toggleFpsCounter);
        addButton("HUD: " + onOff(ZavState.showHud), x, y + 104, 116, this::toggleHud);
        addButton("FULLBRIGHT: " + onOff(ZavState.fullbright), x + 124, y + 104, 116, this::toggleFullbright);
        addButton("ZOOM: " + onOff(ZavState.zoom), x, y + 130, 116, this::toggleZoom);
        addButton("CPS: " + onOff(ZavState.showCps), x, y + 156, 116, this::toggleCps);
        addButton("INSTALLED MODS", x + 124, y + 156, 116, this::openMods);
        addButton("BACK", x, this.height - 32, 240, this::back);
    }

    @Override
    public void render(DrawContext context, int mouseX, int mouseY, float delta) {
        // Fabric Screen API already blurs the world before screen rendering. Calling
        // Screen.renderBackground here would blur a second time and crash Minecraft.
        context.fill(0, 0, this.width, this.height, 0xB0000000);
        context.drawText(this.client.textRenderer, Text.literal("ZAV CLIENT"), this.width / 2, this.height / 4 - 24, ZavTheme.PURPLE, true);
        context.drawText(this.client.textRenderer, Text.literal("Modules and performance controls"), this.width / 2, this.height / 4 - 8, ZavTheme.MUTED, true);
        if (ZavState.showCps) {
            String cps = "LMB " + CpsTracker.left() + "   RMB " + CpsTracker.right() + " CPS";
            context.drawText(this.client.textRenderer, Text.literal(cps),
                    this.width / 2 - this.client.textRenderer.getWidth(cps) / 2,
                    this.height - 56, ZavTheme.PURPLE, true);
        }
        super.render(context, mouseX, mouseY, delta);
    }

    private GameOptionsAccessor options() {
        return (GameOptionsAccessor) this.client.options;
    }

    private void addButton(String label, int x, int y, int width, Runnable action) {
        addDrawableChild(ButtonWidget.builder(Text.literal(label), button -> action.run()).dimensions(x, y, width, 22).build());
    }

    private String fpsLabel() {
        int value = options().zav$maxFps().getValue();
        return value >= 260 ? "UNLIMITED" : Integer.toString(value);
    }

    private static String onOff(boolean value) {
        return value ? "ON" : "OFF";
    }

    private static int next(int[] values, int current) {
        for (int value : values) {
            if (value > current) {
                return value;
            }
        }
        return values[0];
    }

    private void save() {
        this.client.options.write();
    }

    private void refresh() {
        this.client.setScreen(new ZavMenuScreen(this.parent));
    }

    private void cycleFpsLimit() {
        options().zav$maxFps().setValue(next(FPS_STEPS, options().zav$maxFps().getValue()));
        save();
        refresh();
    }

    private void cycleRenderDistance() {
        options().zav$viewDistance().setValue(next(VIEW_STEPS, options().zav$viewDistance().getValue()));
        save();
        refresh();
    }

    private void cycleSimulationDistance() {
        options().zav$simulationDistance().setValue(next(SIM_STEPS, options().zav$simulationDistance().getValue()));
        save();
        refresh();
    }

    private void toggleFpsCounter() {
        ZavState.showFps = !ZavState.showFps;
        refresh();
    }

    private void toggleCps() {
        ZavState.showCps = !ZavState.showCps;
        refresh();
    }

    private void toggleHud() {
        ZavState.showHud = !ZavState.showHud;
        refresh();
    }

    private void toggleFullbright() {
        ZavState.fullbright = !ZavState.fullbright;
        options().zav$gamma().setValue(ZavState.fullbright ? 1.0 : 0.0);
        save();
        refresh();
    }

    private void toggleZoom() {
        ZavState.zoom = !ZavState.zoom;
        if (ZavState.zoom) {
            ZavState.normalFov = options().zav$fov().getValue();
            options().zav$fov().setValue(30);
        } else {
            options().zav$fov().setValue(ZavState.normalFov);
        }
        save();
        refresh();
    }

    private void openMods() {
        this.client.setScreen(new ZavModsScreen(this));
    }

    private void back() {
        if (this.parent != null) {
            this.client.setScreen(this.parent);
        } else {
            this.client.setScreen(new TitleScreen());
        }
    }
}
