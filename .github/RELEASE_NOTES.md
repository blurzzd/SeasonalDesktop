## Overview

**Solstice (SeasonalDesktop)** turns your Windows 11 desktop into a living seasonal scene: snow that piles up on your windows and taskbar, rain with lightning, drifting autumn leaves and cherry blossoms, fireworks, an animated desktop fox, and a full Christmas mode — all in a transparent, click-through overlay that stays out of your way.

## Downloads

| File | Description |
| --- | --- |
| `SeasonalDesktop-Setup-v*-x64.exe` | Recommended. Inno Setup installer (per-user by default, no admin needed). |
| `SeasonalDesktop-Portable-v*-x64.zip` | Portable build. Extract anywhere and run `Solstice.exe`. |
| `SHA256SUMS.txt` | SHA-256 checksums for both files. |

## Main features
- Five weather effects: winter snow, rain/monsoon with lightning, autumn leaves, cherry blossoms, fireworks
- Snow accumulation on window top edges and the taskbar, which slides off when you move or resize windows
- Snowballs you can throw, and snowmen you can build, customise, drag and remove
- **Ember**, an animated desktop fox you can pet
- Christmas mode: Santa's sleigh, up to 3 decoratable trees, a daily gift, and a taskbar snowplough
- Mini-games: snowball throwing and a slingshot with bell targets, plus collectibles and achievements
- Wallpaper gallery with 10 built-in generated wallpapers, favourites, import, and per-monitor apply
- Multi-monitor and mixed-DPI support, 30–240 Hz frame rate setting, pausing for fullscreen apps, battery and idle throttling
- Optional procedural ambient audio (off by default)

## System requirements
- Windows 11 x64 (Windows 10 x64 1809+ should work but is not the primary target)
- No .NET installation needed (the build is self-contained)
- About 400 MB of disk space

## Installation
1. Download `SeasonalDesktop-Setup-v*-x64.exe`.
2. Run it. **The installer is not code-signed**, so Windows SmartScreen may show "Windows protected your PC". Click **More info → Run anyway**.
3. Solstice starts in the system tray (snowflake icon). Double-click the icon to open the Control Center.

## Known limitations
- Unsigned binaries, so expect a SmartScreen / unknown-publisher warning.
- The overlay is a single topmost layer. Snow on a window's top edge can draw over a window that partly covers that edge.
- Snow does not interact with windows of elevated (admin) apps beyond reading their position.
- Static wallpapers only. Animated effects run in the overlay rather than behind desktop icons.
- The fox, snowmen, trees and mini-games appear on the primary monitor only. Weather runs on every monitor.
- No ARM64 build yet. There is no "Summer" theme (summer maps to fireworks).

## Reporting bugs
Open an issue at https://github.com/blurzzd/SeasonalDesktop/issues. Please include your Windows build, monitor setup (count, resolution, scaling, refresh rate), and the log from `%LOCALAPPDATA%\SolsticeDesktop\logs\`.
