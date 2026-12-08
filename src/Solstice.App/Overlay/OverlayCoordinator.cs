using System.Windows.Threading;
using Microsoft.Win32;
using Solstice.Core.Models;
using Solstice.Core.Services;
using Solstice.Engine.Audio;
using Solstice.Engine.Simulation;
using Solstice.Platform;

namespace Solstice.App.Overlay;

public sealed class OverlayCoordinator : IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly WorldStateService _worldStateService;
    private readonly MonitorManager _monitorManager;
    private readonly FullscreenAndPowerMonitor _powerMonitor;
    private readonly SeasonalAutomationService _seasonalService;
    private readonly AmbientAudioService _audioService;

    private readonly List<OverlayWindow> _overlays = new();
    private readonly DispatcherTimer _supervisorTimer;

    public bool IsFullscreenPaused { get; private set; }
    public bool IsPowerThrottled { get; private set; }
    public bool IsIdleThrottled { get; private set; }

    public event Action<DailyGiftReward>? GiftOpened;
    public event Action<string>? AchievementUnlocked;
    public event Action? StatusUpdated;

    public OverlayCoordinator(
        SettingsService settingsService,
        WorldStateService worldStateService,
        MonitorManager monitorManager,
        FullscreenAndPowerMonitor powerMonitor,
        SeasonalAutomationService seasonalService,
        AmbientAudioService audioService)
    {
        _settingsService = settingsService;
        _worldStateService = worldStateService;
        _monitorManager = monitorManager;
        _powerMonitor = powerMonitor;
        _seasonalService = seasonalService;
        _audioService = audioService;

        _supervisorTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
        _supervisorTimer.Tick += OnSupervisorTick;

        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        _settingsService.SettingsChanged += _ => RefreshState();
    }

    public void Start()
    {
        _audioService.Initialize();
        _seasonalService.ApplyIfEnabled(_settingsService.Current, DateTime.Now);
        RebuildOverlays();
        _supervisorTimer.Start();
        RefreshState();
    }

    public void RebuildOverlays()
    {
        CloseAllOverlays();
        var monitors = _monitorManager.GetMonitors();
        var disabled = _settingsService.Current.DisabledMonitorIds;

        foreach (var mon in monitors)
        {
            if (disabled.Contains(mon.DeviceId))
                continue;

            var overlay = new OverlayWindow(mon, _settingsService, _worldStateService, _audioService);
            overlay.GiftOpened += r => GiftOpened?.Invoke(r);
            overlay.AchievementUnlocked += a => AchievementUnlocked?.Invoke(a);
            overlay.Show();
            _overlays.Add(overlay);
        }

        RefreshState();
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            AppLogger.Info("Display settings changed; rebuilding monitor overlays.");
            RebuildOverlays();
        });
    }

    private void OnSupervisorTick(object? sender, EventArgs e)
    {
        var s = _settingsService.Current;

        if (_seasonalService.ApplyIfEnabled(s, DateTime.Now))
            _settingsService.Save();

        IsFullscreenPaused = s.Performance.PauseOnFullscreen && _powerMonitor.IsFullscreenAppActive();
        IsPowerThrottled = s.Performance.ReduceOnBatterySaver && _powerMonitor.IsBatterySaverOrOnBattery(out _);
        IsIdleThrottled = s.Performance.ReduceOnIdle && _powerMonitor.GetIdleSeconds() >= s.Performance.IdleTimeoutSeconds;

        RefreshState();
    }

    public void RefreshState()
    {
        var s = _settingsService.Current;
        bool paused = !s.EffectsEnabled || s.IsPaused || IsFullscreenPaused;

        float qualityScale = s.Performance.Quality switch
        {
            QualityPreset.Low => 0.4f,
            QualityPreset.Medium => 0.72f,
            _ => 1.0f
        };

        int fps = s.Performance.Quality switch
        {
            QualityPreset.Low => Math.Min(30, s.Performance.TargetFps),
            QualityPreset.Medium => Math.Min(60, s.Performance.TargetFps),
            _ => s.Performance.TargetFps
        };

        if (IsPowerThrottled)
        {
            qualityScale *= 0.55f;
            fps = Math.Min(fps, 30);
        }
        if (IsIdleThrottled)
        {
            qualityScale *= 0.45f;
            fps = Math.Min(fps, 20);
        }

        foreach (var ov in _overlays)
            ov.SetThrottleState(paused, qualityScale, fps);

        _audioService.SyncState(s, paused);
        StatusUpdated?.Invoke();
    }

    public void TogglePause()
    {
        _settingsService.Current.IsPaused = !_settingsService.Current.IsPaused;
        _settingsService.Save();
    }

    public void TriggerFireworks()
    {
        foreach (var ov in _overlays) ov.TriggerManualFireworks();
    }

    public void SummonSanta()
    {
        var primary = _overlays.FirstOrDefault(o => o.Monitor.IsPrimary) ?? _overlays.FirstOrDefault();
        primary?.SummonSanta();
    }

    public void TriggerSnowplough()
    {
        var primary = _overlays.FirstOrDefault(o => o.Monitor.IsPrimary) ?? _overlays.FirstOrDefault();
        primary?.TriggerSnowplough();
    }

    public void BuildSnowman()
    {
        var primary = _overlays.FirstOrDefault(o => o.Monitor.IsPrimary) ?? _overlays.FirstOrDefault();
        primary?.BuildSnowmanAtCenter();
    }

    public void ClearSnow()
    {
        foreach (var ov in _overlays) ov.ClearAccumulation();
    }

    public void ResetSlingshot()
    {
        var primary = _overlays.FirstOrDefault(o => o.Monitor.IsPrimary) ?? _overlays.FirstOrDefault();
        if (primary is not null)
            primary.Slingshot.ResetSession((float)primary.Width, (float)primary.Height - 48f);
    }

    public DailyGiftReward? OpenDailyGiftFromUi()
    {
        var primary = _overlays.FirstOrDefault(o => o.Monitor.IsPrimary) ?? _overlays.FirstOrDefault();
        if (primary is null) return null;
        return primary.ChristmasSys.OpenDailyGift(
            _worldStateService.Current.DailyGifts,
            (float)primary.Width - 96f,
            (float)primary.Height - 72f,
            primary.WeatherSim.Pool);
    }

    private void CloseAllOverlays()
    {
        foreach (var ov in _overlays)
        {
            try { ov.Close(); } catch { }
        }
        _overlays.Clear();
    }

    public void Dispose()
    {
        _supervisorTimer.Stop();
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        CloseAllOverlays();
    }
}
