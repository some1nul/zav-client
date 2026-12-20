# Zav Client

A Windows Minecraft Java launcher with the Zav dark/purple styling, a real in-game module menu, and per-profile game folders.

## What is included

- Microsoft device-code sign-in for every user with their **own** Microsoft account.
- A fixed public Minecraft Java Launcher registration is embedded in the source. There is no editable app ID and no personal Azure app in this repository.
- Automatic offline mode when the launcher cannot reach Mojang. Selecting offline mode never removes the saved Microsoft session; the Microsoft button restores it without another sign-in.
- Original launcher layout and controls. The editable Microsoft app ID field has been removed; everyone signs in with the fixed public Minecraft Java registration above.
- RAM allocation control in the Settings menu, saved to `%APPDATA%\.zavclient\settings.json` and applied the next time a game starts.
- Optional CurseForge API key field in the same Settings window. CurseForge keys are DPAPI-encrypted for the current Windows user.
- All released Minecraft Java versions from the Mojang manifest, plus a custom version field.
- Modrinth and CurseForge modpack import, Fabric/Quilt/Forge/NeoForge profiles, and per-profile logs.
- Fabric menu mod with FPS counter, LMB/RMB CPS, FPS limit, render/simulation distance, fullbright, zoom, HUD toggle, installed mods list, and Zav wallpaper/styling. The old high-FPS/low-end preset button has been removed. Inventory and container screens keep the vanilla blurred world instead of the wallpaper.

## Privacy

No Microsoft account, refresh token, offline identity, API key, profile, instance, modpack, or world is stored in this repository or in either download.

All local state lives outside the install folder at:

```
%APPDATA%\.zavclient\
```

The `.gitignore` in this repository excludes those files. The installer adds Start Menu and desktop shortcuts and contains only the launcher executable and this readme. Uninstalling Zav Client removes the app and both shortcuts, but leaves your game data and saved sign-in intact.

## Build from source

Requirements: Windows x64, .NET SDK 9, and the `Libraries` folder shipped with this source tree. The menu mod needs Java 21 and Gradle.

```powershell
# Launcher
dotnet publish ZavClient\ZavClient.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ..\..\publish4

# Menu mod
cd ZavMenu
gradle clean build --no-daemon
```

`build-release.ps1` produces both distributions in `Release\`:

- `ZavClient-Portable.zip` — unzip and run `ZavClient.exe`.
- `ZavClientSetup.exe` — per-user installer with Start Menu and desktop shortcuts; no administrator rights required.

Both are self-contained and do not need a .NET runtime installed.

## Notes

Stable 240 FPS is not guaranteed on low-end hardware such as an i5-9400H with MX150 graphics and 8 GB RAM. The menu can show and limit FPS; it cannot make the hardware render faster than it can.
