# Solstice — Architecture & Engineering Design

**Solstice** is an original, production-quality interactive seasonal desktop experience built specifically for **Windows 11 (64-bit)**. It transforms the desktop into a living seasonal environment with five realistic weather effects, interactive desktop companions, Christmas events, mini-games, a built-in wallpaper gallery, optional procedural ambient audio, and a modern Windows 11 Fluent Design control center.

---

## 1. Proposed Technology Stack

| Layer | Technology | Rationale |
| :--- | :--- | :--- |
| **Runtime & Language** | **C# 12 / .NET 8 (LTS)** (`net8.0-windows10.0.22621.0`) | Native Windows 11 performance, modern structs/spans for zero-allocation particle pools, self-contained `win-x64` single-file deployment with no runtime prerequisites. |
| **Control Center UI** | **WPF (.NET 8) + `Wpf.Ui` (Fluent Design)** | Authentic Windows 11 Mica/Acrylic aesthetic, NavigationView, theme awareness (Light/Dark/System), native DWM rounded corners, and mature multi-window + tray integration. |
| **Overlay Renderer** | **SkiaSharp (`SKElement` / `SKCanvas`) + Pooled Struct Particle Engine** | Anti-aliased vector graphics, radial gradients, glow/blur shaders (`SKMaskFilter`), crisp procedural rendering of snowflakes, leaves, petals, rain, fireworks, fox, snowmen, Santa, trees, and UI badges at 60 FPS with minimal GC pressure. |
| **Desktop Integration** | **Win32 P/Invoke & COM (`user32`, `dwmapi`, `shcore`, `shell32`, `IDesktopWallpaper`)** | True per-pixel transparent borderless overlays (`WS_EX_LAYERED`, `WS_EX_TOOLWINDOW`, `WS_EX_NOACTIVATE`), dynamic hit-tested click-through (`WS_EX_TRANSPARENT`), `DwmGetWindowAttribute` window tracking, taskbar bounds (`Shell_TrayWnd` / `Shell_SecondaryTrayWnd`), fullscreen detection (`SHQueryUserNotificationState`), per-monitor DPI, global hotkeys (`RegisterHotKey`), and per-monitor wallpapers. |
| **Audio Engine** | **NAudio (`WaveOutEvent` / `AudioFileReader` / `MixingSampleProvider`) + Procedural WAV Synthesizer** | Lightweight, zero-licensing-risk original ambient audio loops (winter wind, rain, distant thunder, autumn breeze, spring birdsong, sleigh bells, fireworks) synthesized locally on first launch; muted by default. |
| **Persistence** | **System.Text.Json (Atomic Local Storage)** | Human-readable, schema-versioned local storage in `%LOCALAPPDATA%\SolsticeDesktop\` (`settings.json`, `worldstate.json`, `logs/`). Zero cloud/account dependencies. |
| **Packaging & Installer** | **Self-Contained `win-x64` Publish + Native User-Scope `SolsticeSetup.exe`** | Installs to `%LOCALAPPDATA%\Programs\Solstice`, registers Start Menu/Desktop shortcuts and Windows 11 Installed Apps (`HKCU\...\Uninstall\SolsticeDesktop`), requires **no admin privileges**, and uninstalls cleanly. |

---

## 2. Architecture Diagram

```mermaid
flowchart TB
    subgraph Shell["Application Shell & Lifecycle"]
        SingleInst["Single-Instance Guard (Mutex + IPC)"]
        Tray["System Tray Service (NotifyIcon + Context Menu)"]
        Hotkey["Global Hotkey Manager (RegisterHotKey)"]
        Scheduler["Seasonal Automation & Event Scheduler"]
        PerfMon["Performance / Fullscreen / Idle / Battery Monitor"]
    end

    subgraph UI["Windows 11 Fluent Control Center (WPF + Wpf.Ui)"]
        Dash["Dashboard Page"]
        EffectsUI["Effects Config Page"]
        CharsUI["Characters Page"]
        EventsUI["Seasonal Events Page"]
        WallUI["Wallpaper Gallery Page"]
        GamesUI["Mini-Games & Achievements Page"]
        SettingsUI["Settings Page"]
    end

    subgraph Desktop["Win32 Desktop Integration Layer"]
        MonMgr["Multi-Monitor & DPI Manager"]
        WinTrack["Window & Taskbar Surface Tracker (DWM + Z-Order)"]
        HitTest["Selective Click-Through Controller (WS_EX_TRANSPARENT)"]
        WallCOM["IDesktopWallpaper COM Service"]
    end

    subgraph Engine["60 FPS Simulation & Rendering Engine (Per-Monitor)"]
        Loop["Frame Scheduler (60 FPS / Adaptive Throttle)"]
        Pool["Pooled Particle Systems (Snow, Rain, Leaves, Blossoms, Fireworks)"]
        Accum["Surface Accumulation & Window-Slide Physics"]
        Entities["Interactive Entities (Fox, Snowmen, Snowballs, Trees, Santa, Plough, Gifts)"]
        MiniGames["Mini-Games (Snowball Throw, Slingshot, Collectibles)"]
        Renderer["SkiaSharp Vector & Shader Renderer"]
    end

    subgraph Infra["Core Services"]
        Store["JSON Settings & World State Store"]
        Audio["NAudio Ambient & SFX Engine"]
        Logger["Rolling File Logger"]
    end

    SingleInst --> Tray
    Tray --> UI
    Hotkey --> Loop
    Scheduler --> Loop
    PerfMon --> Loop
    PerfMon --> Audio

    UI <--> Store
    UI --> Loop
    UI --> WallCOM
    UI --> Audio

    MonMgr --> Engine
    WinTrack --> Accum
    WinTrack --> Entities
    HitTest <--> Entities
    HitTest <--> MiniGames

    Loop --> Pool
    Loop --> Accum
    Loop --> Entities
    Loop --> MiniGames
    Pool --> Renderer
    Accum --> Renderer
    Entities --> Renderer
    MiniGames --> Renderer
```

---

## 3. Project Folder Structure

```text
e:\projectsnowflake\
├── Solstice.sln
├── docs\
│   ├── ARCHITECTURE.md
│   └── USER_GUIDE.md
├── src\
│   ├── Solstice.Core\                 # Domain models, settings, state, logging, seasonal automation
│   │   ├── Models\
│   │   │   ├── AppSettings.cs
│   │   │   ├── WeatherEffectType.cs
│   │   │   ├── WorldState.cs          # Snowmen, Christmas trees, daily gifts, scores, achievements
│   │   │   ├── WallpaperItem.cs
│   │   │   └── SurfaceRect.cs
│   │   ├── Services\
│   │   │   ├── SettingsService.cs
│   │   │   ├── WorldStateService.cs
│   │   │   ├── SeasonalAutomationService.cs
│   │   │   └── AppLogger.cs
│   │   └── Solstice.Core.csproj
│   │
│   ├── Solstice.Platform\             # Windows 11 Win32/DWM/COM desktop integration
│   │   ├── Native\
│   │   │   ├── Win32Native.cs
│   │   │   └── DesktopWallpaperCom.cs
│   │   ├── MonitorManager.cs
│   │   ├── WindowSurfaceTracker.cs
│   │   ├── FullscreenAndPowerMonitor.cs
│   │   ├── GlobalHotkeyService.cs
│   │   ├── StartupRegistryService.cs
│   │   ├── WallpaperService.cs
│   │   └── Solstice.Platform.csproj
│   │
│   ├── Solstice.Engine\               # 60 FPS particle simulation, physics, characters, mini-games, SkiaSharp renderer
│   │   ├── Simulation\
│   │   │   ├── ParticlePool.cs
│   │   │   ├── WeatherSimulation.cs
│   │   │   ├── SnowAccumulationSystem.cs
│   │   │   ├── DesktopFoxEntity.cs
│   │   │   ├── SnowmanSystem.cs
│   │   │   ├── ChristmasSystem.cs     # Santa sleigh, trees, daily gift, snowplough
│   │   │   ├── SlingshotGame.cs
│   │   │   └── CollectiblesSystem.cs
│   │   ├── Rendering\
│   │   │   ├── SceneRenderer.cs
│   │   │   ├── WeatherRenderer.cs
│   │   │   ├── CharacterRenderer.cs
│   │   │   ├── ChristmasRenderer.cs
│   │   │   └── WallpaperGenerator.cs  # Generates high-res built-in seasonal wallpapers
│   │   ├── Audio\
│   │   │   ├── ProceduralAudioSynthesizer.cs
│   │   │   └── AmbientAudioService.cs
│   │   └── Solstice.Engine.csproj
│   │
│   ├── Solstice.App\                  # Main WPF Windows 11 app, transparent overlays, tray icon, Fluent UI
│   │   ├── Overlay\
│   │   │   ├── OverlayWindow.xaml(.cs)
│   │   │   └── OverlayCoordinator.cs
│   │   ├── Views\
│   │   │   ├── MainWindow.xaml(.cs)
│   │   │   ├── DashboardPage.xaml(.cs)
│   │   │   ├── EffectsPage.xaml(.cs)
│   │   │   ├── CharactersPage.xaml(.cs)
│   │   │   ├── SeasonalEventsPage.xaml(.cs)
│   │   │   ├── WallpapersPage.xaml(.cs)
│   │   │   ├── MiniGamesPage.xaml(.cs)
│   │   │   ├── SettingsPage.xaml(.cs)
│   │   │   └── GiftDialog.xaml(.cs)
│   │   ├── Services\
│   │   │   ├── TrayIconService.cs
│   │   │   └── SingleInstanceService.cs
│   │   ├── App.xaml(.cs)
│   │   └── Solstice.App.csproj
│   │
│   └── Solstice.Installer\            # User-scope Windows 11 GUI Installer & Uninstaller
│       ├── InstallerWindow.xaml(.cs)
│       └── Solstice.Installer.csproj
│
├── tests\
│   └── Solstice.Tests\                # Unit & integration tests for physics, pooling, persistence, seasonal logic
│       └── Solstice.Tests.csproj
└── scripts\
    └── build-release.ps1              # End-to-end build, test, publish, and installer packaging script
```

---

## 4. Development Milestones

1. **Phase 1 — Architecture & Shell**: Solution structure, `Solstice.Core`, `Solstice.Platform` Win32/DWM services, per-monitor transparent overlay windows, selective click-through, single-instance guard, system tray icon, global hotkey.
2. **Phase 2 — Weather Engine**: Pooled struct particle system + SkiaSharp renderer for Snow, Rain/Monsoon (splashes, glass droplets, lightning), Autumn Leaves (mouse scattering, wind), Spring Cherry Blossoms, and Fireworks (rockets, bursts, trails, embers, patterns, scheduled/manual launch).
3. **Phase 3 — Desktop Interactions & Fox**: Surface accumulation on window edges and taskbar, window-movement slide physics, melting, snowball pickup/throw, snowman building/customization/repositioning, and **Ember** the interactive Desktop Fox (walk, sit, sleep, stretch, follow cursor, pet with hearts, snowman interaction, accessories).
4. **Phase 4 — Christmas Experience**: Animated Santa & reindeer sleigh flights (manual + scheduled), up to 3 draggable/decoratable Christmas trees (lights, baubles, bells, stars, garlands, styles), Daily Christmas Gifts near the taskbar with greeting cards & progress tracking, and the taskbar Snowplough.
5. **Phase 5 — Mini-Games & Audio**: Snowball Game, functional Slingshot Game with festive bell targets & scoring, Seasonal Discoveries (hidden collectibles & achievements), and NAudio procedural ambient + SFX engine.
6. **Phase 6 — Fluent UI, Wallpapers & Automation**: Complete Windows 11 Fluent Control Center (all 7 pages fully wired), built-in procedural wallpaper gallery + per-monitor `IDesktopWallpaper` + import/favorites, and Seasonal Automation with custom date ranges.
7. **Phase 7 — Optimization, Testing & Release**: Unit tests, multi-monitor & DPI verification, fullscreen/idle/battery throttling, self-contained publish, native Windows 11 installer/uninstaller (`SolsticeSetup.exe`), and documentation.

---

## 5. Technical Risks & Windows 11 Limitations

| Risk / Limitation | Root Cause on Windows 11 | Practical Solution in Solstice |
| :--- | :--- | :--- |
| **Taskbar Z-Order Overlays** | Windows 11's `Shell_TrayWnd` sits in the topmost band; standard `Topmost` windows can occasionally drop behind the Start Menu or taskbar after UAC/focus switches. | Overlay uses `WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` and periodically verifies Z-order only when not in fullscreen mode. Accumulation and characters rest cleanly on the taskbar's top edge (`taskbarRect.Top`). |
| **Per-Window True Interleaved Z-Order** | Windows does not allow a single transparent overlay window to render *between* two arbitrary third-party windows without injecting DLLs (which triggers AV/anti-cheat). | Solstice tracks visible window top edges in Z-order using `EnumWindows` + `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` + `DWMWA_CLOAKED` filtering, clipping occluded segments so snow/leaves only appear on *exposed* window edges. Users can also toggle "Render Above Windows" vs "Desktop-Focused" behavior. |
| **Elevated (Admin) Windows** | UIPI prevents non-elevated processes from interacting with elevated windows, though `GetWindowRect` and `DwmGetWindowAttribute` still succeed for reading bounds. | Solstice runs **without administrator privileges** and only reads bounds (never injects or hooks elevated processes). |
| **Selective Click-Through Without Hook Lag** | A global `WH_MOUSE_LL` hook can introduce input latency in games and triggers security heuristics. | Solstice keeps `WS_EX_TRANSPARENT` enabled by default and polls `GetCursorPos` on the animation tick. Only when the cursor hovers over an interactive entity's bounding box (or during an active drag) is `WS_EX_TRANSPARENT` removed, restoring it immediately on exit. |
| **Animated Wallpaper Behind Icons** | Windows 11 24H2 changed `Progman`/`WorkerW` layering compared to Windows 10, making legacy `WorkerW` parenting brittle across explorer restarts. | Static wallpapers are applied reliably per-monitor via the official `IDesktopWallpaper` COM interface, while live seasonal animations run safely in the per-monitor overlay layer. |
| **Fullscreen Games & Anti-Cheat** | Overlay windows over exclusive/borderless fullscreen games can cause stutter or trigger anti-cheat warnings. | `SHQueryUserNotificationState` + foreground full-monitor rect detection automatically suspends rendering and hides the overlay whenever a fullscreen game or video is active. |
