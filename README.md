# Solstice (SeasonalDesktop)

**Solstice** is an interactive seasonal desktop experience for **Windows 11 (64-bit)** built with C# / .NET 8, WPF (`WPF-UI` Fluent Design), SkiaSharp, NAudio, and native Win32/DWM/COM desktop integration.

It brings your desktop to life with realistic weather effects, snow that accumulates on your windows and taskbar (and slides off when you move or resize windows), a charming interactive desktop fox, a Christmas mode, lightweight mini-games, optional procedural ambient soundscapes, and a built-in wallpaper gallery — all inside a transparent, click-through overlay that stays out of your way while you work or game.

---

## Features

### Implemented in v1.0.0

- **Five Independent Weather Effects**
  - **Animated Snowfall**: Multi-shape crystal snowflakes, wind drift, cursor swirl, smooth rounded-corner snow accumulation on desktop windows and the Windows 11 taskbar, inertia-based window-slide & resize-spill snow slabs, gradual melting, and adjustable intensity/speed/density.
  - **Rain & Lightning**: Drizzle, Normal, and Heavy presets, water splashes on desktop window boundaries, sliding virtual glass droplets, occasional lightning flashes, and optional thunder SFX.
  - **Autumn Leaves**: Three color palettes (`ClassicGold`, `CrimsonMaple`, `ForestAmber`), maple/oak/birch leaf shapes, tumbling wind physics, window & taskbar accumulation, and cursor scattering.
  - **Cherry Blossoms**: Three spring themes (`SoftSakura`, `WhiteBlossom`, `TwilightPetal`), notched drifting sakura petals, temporary window accumulation, and cursor scattering.
  - **Fireworks**: Four explosion patterns (`Chrysanthemum`, `Willow`, `Ring`, `Starburst`), glowing rocket trails & embers, manual launch, automatic launch interval, and scheduled evening hour mode.
- **Snowballs & Snowmen**
  - Scoop snow from the taskbar (or enable **Snowball Game** mode) to pick up and throw snowballs.
  - Stack three snowballs on the taskbar—or click **Build Snowman**—to create customizable snowmen (left-click to cycle hats/scarves/buttons, drag to move, right-click to remove).
- **Desktop Fox (Ember)**
  - Walks along the Windows 11 taskbar, sits, sleeps (with floating `Zzz`), stretches, looks around, occasionally follows your mouse, inspects snowmen, wears seasonal accessories (`Scarf`, `SantaHat`, `FlowerCrown`, `AutumnLeaf`), and displays rising hearts when petted.
- **Santa & Christmas Mode**
  - Animated Santa Claus & 3 galloping reindeer flying across the desktop (manual summon + scheduled intervals).
  - Up to **3 draggable Christmas trees** with 3 styles and customizable twinkling lights, baubles, bells, star toppers, and garlands.
  - **Daily Christmas Gifts** near the taskbar with 12+ original greeting cards and local progress tracking.
  - **Taskbar Snowplough** that automatically drives across the taskbar to clear deep snow (or on demand).
- **Interactive Mini-Games & Discoveries**
  - **Snowball Game** and **Slingshot Game** (pull back, aim with dotted trajectory arc, hit swinging festive bells for high scores).
  - Occasional floating **Seasonal Collectibles** and **8 unlockable achievements**.
- **Built-In Wallpaper Gallery**
  - 10 generated 1920×1080 seasonal wallpapers (Winter, Rainy, Autumn, Spring, Christmas), category filters, search, favorites, custom image import, and per-monitor application via Windows 11's `IDesktopWallpaper` COM interface.
- **Multi-Monitor, High Refresh Rate & Performance Controls**
  - Per-monitor transparent overlays with mixed-DPI (`PerMonitorV2`) awareness and dynamic display-change handling.
  - Target refresh rate selector: **30 / 60 / 120 / 144 / 165 / 240 Hz**.
  - Automatic pause during fullscreen games/videos (`SHQueryUserNotificationState` + foreground bounds check), battery-saver throttling, idle throttling, quality presets (`Low`, `Medium`, `High`, `Custom`), and a customizable global pause hotkey (`Ctrl+Shift+Alt+P`).
- **Optional Procedural Ambient Audio**
  - Synthesized gentle winter wind, rain, distant thunder, autumn breeze, spring birdsong, sleigh bells, and firework bursts. **Muted/off by default** until enabled in Settings.
- **Seasonal Automation**
  - Optional automatic switching by calendar month/date with custom ranges and manual override.

### Planned / Not Yet Implemented

- Dedicated Summer beach/butterfly/dandelion effects (Summer currently maps to Fireworks).
- Animated live wallpapers behind desktop icons (Windows 11 24H2 `WorkerW` changes make behind-icon layering brittle; static per-monitor wallpapers + live overlay are used instead).
- Windows ARM64 release builds.
- Code-signed installer binaries.

---

## Screenshots

### Desktop Weather & Seasonal Effects (Rendered by Solstice Engine)
| Winter Snow, Snowman, Ember & Christmas Mode | Autumn Leaves |
| :---: | :---: |
| ![Winter Snow](docs/screenshots/effect-winter-snow.png) | ![Autumn Leaves](docs/screenshots/effect-autumn-leaves.png) |

| Spring Cherry Blossoms | Rain & Monsoon |
| :---: | :---: |
| ![Cherry Blossoms](docs/screenshots/effect-cherry-blossoms.png) | ![Rain](docs/screenshots/effect-rain.png) |

| Fireworks |
| :---: |
| ![Fireworks](docs/screenshots/effect-fireworks.png) |

---

## System Requirements

- **OS**: Windows 11 (64-bit / x64). Windows 10 x64 (1809+) is compatible but secondary.
- **Runtime**: None required — releases are published as self-contained .NET 8 `win-x64` packages.
- **Disk Space**: ~400 MB for installed files, generated wallpapers, and synthesized WAV audio cache.
- **Privileges**: Standard user account (no administrator privileges required).

---

## Installation

### Recommended: Windows Installer
1. Download `SeasonalDesktop-Setup-v1.0.0-x64.exe` from the [GitHub Releases](https://github.com/blurzzd/SeasonalDesktop/releases) page.
2. Run the installer.
   > **SmartScreen Notice**: Because this open-source release is **not digitally code-signed**, Windows Defender SmartScreen may display an *"Unknown publisher"* warning. Click **More info → Run anyway** to proceed. You can verify file integrity against `SHA256SUMS.txt` on the release page.
3. Choose optional Desktop shortcut and Launch-at-Startup tasks. By default, Solstice installs per-user without requiring UAC elevation.
4. Uninstall cleanly at any time via **Windows 11 Settings → Apps → Installed Apps → Solstice (SeasonalDesktop)**.

### Portable Version
1. Download `SeasonalDesktop-Portable-v1.0.0-x64.zip` from [GitHub Releases](https://github.com/blurzzd/SeasonalDesktop/releases).
2. Extract to any folder and run `Solstice.exe`.

---

## Configuration

- **System Tray**: Solstice runs in the background with a snowflake icon in the Windows 11 system tray. Double-click the tray icon to open the **Control Center**, or right-click for quick weather switching, pause/resume, fireworks, Santa, and audio mute.
- **Global Pause Hotkey**: Press `Ctrl + Shift + Alt + P` (customizable in **Settings**) to instantly pause or resume all overlays and audio.
- **Local Data & Privacy**: All settings, snowmen, Christmas trees, scores, achievements, generated wallpapers, and rolling logs are stored locally under `%LOCALAPPDATA%\SolsticeDesktop\`. Solstice requires **no account**, contains **no telemetry**, and makes **no network connections**.

---

## Troubleshooting

- **Windows SmartScreen blocks the installer**: The binary is unsigned. Verify its SHA-256 hash against `SHA256SUMS.txt` and click **More info → Run anyway**.
- **Snow disappears over a fullscreen game or video**: This is intentional—Solstice pauses automatically during fullscreen apps. You can toggle this in **Settings → Pause During Fullscreen Apps & Games**.
- **High-refresh-rate monitor feels capped at 60 FPS**: Open **Settings → Performance & Refresh Rate → Target Refresh Rate** and select `120 Hz`, `144 Hz`, `165 Hz`, or `240 Hz`.
- **Logs**: Diagnostic logs are written daily to `%LOCALAPPDATA%\SolsticeDesktop\logs\`.

---

## Development

### Prerequisites
- Windows 11 (64-bit)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Inno Setup 6+](https://jrsoftware.org/isinfo.php) (for building the installer)

### Build, Test & Package
```powershell
# Run unit & engine tests
dotnet test Solstice.sln -c Release

# Run the app locally
dotnet run --project src/Solstice.App/Solstice.App.csproj -c Release

# Build self-contained x64 app, Inno Setup installer, Portable ZIP, and SHA256SUMS.txt
powershell -ExecutionPolicy Bypass -File scripts/build-release.ps1 -Version 1.0.0
```

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), [docs/USER_GUIDE.md](docs/USER_GUIDE.md), [CHANGELOG.md](CHANGELOG.md), and [CONTRIBUTING.md](CONTRIBUTING.md) for more details.

---

## License

Licensed under the [MIT License](LICENSE). Third-party NuGet dependencies: `SkiaSharp` (MIT), `WPF-UI` (MIT), `NAudio` (MIT).
