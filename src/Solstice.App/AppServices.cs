using Solstice.App.Overlay;
using Solstice.App.Services;
using Solstice.Core.Models;
using Solstice.Core.Services;
using Solstice.Engine.Audio;
using Solstice.Engine.Rendering;
using Solstice.Platform;
using Wpf.Ui.Appearance;

namespace Solstice.App;

public sealed class AppServices : IDisposable
{
    public SettingsService Settings { get; } = new();
    public WorldStateService WorldState { get; } = new();
    public MonitorManager Monitors { get; } = new();
    public FullscreenAndPowerMonitor PowerMonitor { get; } = new();
    public SeasonalAutomationService Seasonal { get; } = new();
    public AmbientAudioService Audio { get; } = new();
    public WallpaperGenerator WallpaperGen { get; } = new();
    public WallpaperService Wallpapers { get; } = new();
    public StartupRegistryService Startup { get; } = new();
    public GlobalHotkeyService Hotkeys { get; } = new();
    public OverlayCoordinator Overlays { get; }
    public TrayIconService Tray { get; }

    public AppServices()
    {
        Overlays = new OverlayCoordinator(Settings, WorldState, Monitors, PowerMonitor, Seasonal, Audio);
        Tray = new TrayIconService();
    }

    public void ApplyTheme(AppThemeMode mode)
    {
        var theme = mode switch
        {
            AppThemeMode.Dark => ApplicationTheme.Dark,
            AppThemeMode.Light => ApplicationTheme.Light,
            _ => ApplicationThemeManager.GetSystemTheme() == SystemTheme.Light
                ? ApplicationTheme.Light
                : ApplicationTheme.Dark
        };
        ApplicationThemeManager.Apply(theme);
    }

    public void Dispose()
    {
        Hotkeys.Dispose();
        Overlays.Dispose();
        Audio.Dispose();
        Tray.Dispose();
    }
}
