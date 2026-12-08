using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using SkiaSharp;
using SkiaSharp.Views.Desktop;
using Solstice.Core.Models;
using Solstice.Core.Services;
using Solstice.Engine.Audio;
using Solstice.Engine.Rendering;
using Solstice.Engine.Simulation;
using Solstice.Platform;
using Solstice.Platform.Native;

namespace Solstice.App.Overlay;

public partial class OverlayWindow : Window
{
    public MonitorInfoModel Monitor { get; }
    private readonly SettingsService _settingsService;
    private readonly WorldStateService _worldStateService;
    private readonly AmbientAudioService _audioService;
    private readonly WindowSurfaceTracker _surfaceTracker = new();

    public WeatherSimulation WeatherSim { get; } = new();
    public DesktopFoxEntity Fox { get; } = new();
    public SnowmanSystem SnowmanSys { get; } = new();
    public ChristmasSystem ChristmasSys { get; } = new();
    public SlingshotGame Slingshot { get; } = new();
    public CollectiblesSystem Collectibles { get; } = new();

    private readonly WeatherRenderer _weatherRenderer = new();
    private readonly CharacterAndChristmasRenderer _entityRenderer = new();

    private nint _hwnd;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastFrameTime;
    private double _lastSurfaceScanTime;
    private List<SurfaceRect> _surfaces = new();

    private float _mouseX;
    private float _mouseY;
    private float _mouseVx;
    private float _mouseVy;
    private bool _isDragging;
    private float _dragStartX;
    private float _dragStartY;
    private bool _clickThroughActive = true;
    private bool _externallyPaused;
    private float _qualityScale = 1.0f;
    private int _effectiveTargetFps = 60;

    public event Action<DailyGiftReward>? GiftOpened;
    public event Action<string>? AchievementUnlocked;

    public OverlayWindow(
        MonitorInfoModel monitor,
        SettingsService settingsService,
        WorldStateService worldStateService,
        AmbientAudioService audioService)
    {
        InitializeComponent();
        Monitor = monitor;
        _settingsService = settingsService;
        _worldStateService = worldStateService;
        _audioService = audioService;

        double invScale = monitor.DpiScale > 0.1 ? 1.0 / monitor.DpiScale : 1.0;
        Left = monitor.BoundsLeft * invScale;
        Top = monitor.BoundsTop * invScale;
        Width = monitor.BoundsWidth * invScale;
        Height = monitor.BoundsHeight * invScale;

        Fox.X = (float)(Width * Math.Clamp(worldStateService.Current.FoxPositionXRatio, 0.1f, 0.9f));

        WireSimulationEvents();
        SourceInitialized += OnSourceInitialized;
        Closed += OnWindowClosed;
    }

    private void WireSimulationEvents()
    {
        WeatherSim.ThunderTriggered += () =>
            _audioService.PlayOneShot("thunder.wav", _settingsService.Current, _settingsService.Current.Rain.SoundVolume);

        WeatherSim.FireworkExploded += () =>
            _audioService.PlayOneShot("firework_pop.wav", _settingsService.Current, _settingsService.Current.Fireworks.SoundVolume);

        ChristmasSys.SantaSummoned += () =>
        {
            if (_settingsService.Current.Christmas.SantaBellsSound)
                _audioService.PlayOneShot("sleigh_bells.wav", _settingsService.Current, 0.7f);
        };

        ChristmasSys.DailyGiftOpened += reward =>
        {
            _worldStateService.Save();
            if (_worldStateService.UnlockAchievement("gift_opener"))
                AchievementUnlocked?.Invoke("Holiday Spirit");
            GiftOpened?.Invoke(reward);
        };

        ChristmasSys.TreesChanged += () => _worldStateService.Save();

        Fox.Petted += () =>
        {
            _worldStateService.Current.MiniGames.FoxPetCount++;
            _worldStateService.Save();
            if (_worldStateService.Current.MiniGames.FoxPetCount >= 5 && _worldStateService.UnlockAchievement("fox_whisperer"))
                AchievementUnlocked?.Invoke("Fox Whisperer");
        };

        SnowmanSys.SnowballThrown += () =>
        {
            _worldStateService.Current.MiniGames.SnowballsThrown++;
            _worldStateService.Save();
            if (_worldStateService.Current.MiniGames.SnowballsThrown >= 10 && _worldStateService.UnlockAchievement("snowball_pro"))
                AchievementUnlocked?.Invoke("Snowball Champion");
        };

        SnowmanSys.SnowmanCreated += _ =>
        {
            _worldStateService.Current.MiniGames.SnowmenBuilt++;
            _worldStateService.Save();
            if (_worldStateService.UnlockAchievement("snow_architect"))
                AchievementUnlocked?.Invoke("Snow Architect");
        };

        SnowmanSys.SnowmenChanged += () => _worldStateService.Save();

        Slingshot.BellHit += (score, _) =>
        {
            var stats = _worldStateService.Current.MiniGames;
            stats.SlingshotBellsHit++;
            if (score > stats.SlingshotHighScore) stats.SlingshotHighScore = score;
            _worldStateService.Save();
            _audioService.PlayOneShot("sleigh_bells.wav", _settingsService.Current, 0.55f);
            if (score >= 500 && _worldStateService.UnlockAchievement("bell_ringer"))
                AchievementUnlocked?.Invoke("Festive Bell Ringer");
        };

        Collectibles.CollectibleFound += _ =>
        {
            var stats = _worldStateService.Current.MiniGames;
            stats.CollectiblesFound++;
            _worldStateService.Save();
            if (stats.CollectiblesFound >= 3 && _worldStateService.UnlockAchievement("treasure_hunter"))
                AchievementUnlocked?.Invoke("Seasonal Explorer");
        };
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        Win32Native.ConfigureOverlayWindow(_hwnd, clickThrough: true);
        _clickThroughActive = true;
        CompositionTarget.Rendering += OnCompositionRendering;
    }

    public void SetThrottleState(bool paused, float qualityScale, int targetFps)
    {
        _externallyPaused = paused;
        _qualityScale = qualityScale;
        _effectiveTargetFps = Math.Clamp(targetFps, 15, 240);

        if (paused)
        {
            if (Visibility == Visibility.Visible)
                Visibility = Visibility.Hidden;
        }
        else
        {
            if (Visibility != Visibility.Visible)
                Visibility = Visibility.Visible;
        }
    }

    public void TriggerManualFireworks()
    {
        float w = (float)Width;
        float h = (float)Height;
        for (int i = 0; i < 3; i++)
        {
            WeatherSim.LaunchFirework(w * (0.25f + i * 0.25f), h, _settingsService.Current.Fireworks.Pattern);
        }
        if (_worldStateService.UnlockAchievement("fireworks_maestro"))
            AchievementUnlocked?.Invoke("Fireworks Maestro");
    }

    public void SummonSanta() => ChristmasSys.SummonSanta((float)Width, (float)Height);
    public void TriggerSnowplough() => ChristmasSys.TriggerSnowplough((float)Width);
    public void ClearAccumulation() => WeatherSim.Accumulation.Clear();

    public void BuildSnowmanAtCenter()
    {
        SnowmanSys.CreateSnowman(Monitor.DeviceId, 0.45f + Random.Shared.NextSingle() * 0.25f, _worldStateService.Current.Snowmen);
    }

    private float GetGroundY()
    {
        foreach (var s in _surfaces)
        {
            if (s.IsTaskbar) return s.Top;
        }
        return (float)Height - 48f;
    }

    private void OnCompositionRendering(object? sender, EventArgs e)
    {
        var settings = _settingsService.Current;
        if (_externallyPaused || !settings.EffectsEnabled || settings.IsPaused)
            return;

        double now = _clock.Elapsed.TotalSeconds;
        double minFrameInterval = 1.0 / _effectiveTargetFps;
        if (_effectiveTargetFps < 240 && now - _lastFrameTime < minFrameInterval * 0.90)
            return;

        float dt = (float)Math.Clamp(now - _lastFrameTime, 0.002, 0.05);
        _lastFrameTime = now;

        // Track global cursor position in monitor-local DIPs without invasive hooks
        if (Win32Native.GetCursorPos(out var pt))
        {
            float invScale = Monitor.DpiScale > 0.1f ? 1f / Monitor.DpiScale : 1f;
            float newMx = (pt.X - Monitor.BoundsLeft) * invScale;
            float newMy = (pt.Y - Monitor.BoundsTop) * invScale;
            _mouseVx = (newMx - _mouseX) / dt;
            _mouseVy = (newMy - _mouseY) / dt;
            _mouseX = newMx;
            _mouseY = newMy;
        }

        // Update tracked window & taskbar surfaces at 60Hz (full Z-order scan every 150ms internally)
        _surfaces = _surfaceTracker.CaptureSurfaces(Monitor, settings.InteractWithWindows, settings.InteractWithTaskbar, dt, now);

        // Keep overlay cleanly above Windows 11 taskbar after taskbar clicks without stealing focus
        if (_hwnd != nint.Zero && (now - _lastSurfaceScanTime) >= 1.5)
        {
            _lastSurfaceScanTime = now;
            Win32Native.SetWindowPos(_hwnd, Win32Native.HWND_TOPMOST, 0, 0, 0, 0,
                Win32Native.SWP_NOMOVE | Win32Native.SWP_NOSIZE | Win32Native.SWP_NOACTIVATE);
        }

        float w = (float)Width;
        float h = (float)Height;
        float groundY = GetGroundY();

        WeatherSim.Update(dt, w, h, settings, _surfaces, _mouseX, _mouseY, _mouseVx, _mouseVy, _qualityScale);

        if (Monitor.IsPrimary)
        {
            var world = _worldStateService.Current;
            Fox.Update(dt, w, groundY, settings.Fox, _mouseX, _mouseY, world.Snowmen, WeatherSim.Pool);
            world.FoxPositionXRatio = Math.Clamp(Fox.X / Math.Max(1f, w), 0.05f, 0.95f);

            SnowmanSys.Update(dt, w, groundY, Monitor.DeviceId, _surfaces, world.Snowmen, WeatherSim.Pool);
            ChristmasSys.Update(dt, w, h, groundY, settings.Christmas, WeatherSim.Accumulation, WeatherSim.Pool);

            if (settings.ActiveMiniGame == MiniGameMode.Slingshot)
            {
                Slingshot.EnsureInitialized(w, groundY);
                Slingshot.Update(dt, w, groundY, WeatherSim.Pool);
            }

            Collectibles.Update(dt, w, groundY, settings.ActiveEffect, settings.CollectiblesEnabled);

            UpdateSelectiveClickThrough(w, groundY, settings, world);
        }

        CanvasElement.InvalidateVisual();
    }

    private void UpdateSelectiveClickThrough(float w, float groundY, AppSettings settings, WorldState world)
    {
        if (_hwnd == nint.Zero) return;

        bool wantsInput = _isDragging ||
                          (settings.Fox.Visible && Fox.HitTest(_mouseX, _mouseY, settings.Fox.Scale)) ||
                          SnowmanSys.IsHoveringInteractive(_mouseX, _mouseY, w, groundY, world.Snowmen) ||
                          ChristmasSys.IsHoveringInteractive(_mouseX, _mouseY, w, groundY, settings.Christmas, world.ChristmasTrees, world.DailyGifts) ||
                          (settings.ActiveMiniGame == MiniGameMode.Slingshot && (Slingshot.IsAiming || Slingshot.IsHoveringAnchor(_mouseX, _mouseY))) ||
                          (settings.ActiveMiniGame == MiniGameMode.Snowball && _mouseY >= groundY - 36f && _mouseY <= groundY + 12f) ||
                          Collectibles.HitTest(_mouseX, _mouseY);

        bool desiredClickThrough = !wantsInput;
        if (desiredClickThrough != _clickThroughActive)
        {
            _clickThroughActive = desiredClickThrough;
            Win32Native.SetClickThrough(_hwnd, desiredClickThrough);
        }
    }

    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        var settings = _settingsService.Current;
        if (_externallyPaused || !settings.EffectsEnabled || settings.IsPaused)
            return;

        float scaleX = e.Info.Width / MathF.Max(1f, (float)Width);
        float scaleY = e.Info.Height / MathF.Max(1f, (float)Height);
        canvas.Scale(scaleX, scaleY);

        float w = (float)Width;
        float h = (float)Height;
        float groundY = GetGroundY();

        _weatherRenderer.Render(canvas, w, h, WeatherSim, settings);

        if (Monitor.IsPrimary)
        {
            _entityRenderer.RenderAll(
                canvas, w, groundY, settings, _worldStateService.Current,
                Fox, SnowmanSys, ChristmasSys, Slingshot, Collectibles);
        }
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var pos = e.GetPosition(CanvasElement);
        float x = (float)pos.X;
        float y = (float)pos.Y;
        float w = (float)Width;
        float groundY = GetGroundY();
        var settings = _settingsService.Current;
        var world = _worldStateService.Current;

        _dragStartX = x;
        _dragStartY = y;

        // 1. Collectible click
        if (Collectibles.TryCollect(x, y, WeatherSim.Pool))
            return;

        // 2. Slingshot aiming
        if (settings.ActiveMiniGame == MiniGameMode.Slingshot && Slingshot.TryBeginAim(x, y))
        {
            _isDragging = true;
            CanvasElement.CaptureMouse();
            return;
        }

        // 3. Petting Ember the Fox
        if (settings.Fox.Visible && Fox.HitTest(x, y, settings.Fox.Scale))
        {
            Fox.OnPet(WeatherSim.Pool, settings.Fox.Scale);
            return;
        }

        // 4. Daily Gift or Christmas Tree drag
        if (ChristmasSys.TryBeginInteraction(x, y, w, groundY, settings.Christmas, world.ChristmasTrees, world.DailyGifts, WeatherSim.Pool))
        {
            if (ChristmasSys.DraggedTree is not null)
            {
                _isDragging = true;
                CanvasElement.CaptureMouse();
            }
            return;
        }

        // 5. Snowman or Snowball interaction
        bool snowballMode = settings.ActiveMiniGame == MiniGameMode.Snowball;
        if (SnowmanSys.TryBeginInteraction(x, y, w, groundY, world.Snowmen, WeatherSim.Accumulation, snowballMode, rightClick: false))
        {
            _isDragging = true;
            CanvasElement.CaptureMouse();
        }
    }

    private void OnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        var pos = e.GetPosition(CanvasElement);
        float x = (float)pos.X;
        float y = (float)pos.Y;

        if (!_isDragging)
        {
            // Allow gentle petting by dragging over the fox with left button pressed
            if (e.LeftButton == MouseButtonState.Pressed && _settingsService.Current.Fox.Visible &&
                Fox.HitTest(x, y, _settingsService.Current.Fox.Scale))
            {
                Fox.OnPet(WeatherSim.Pool, _settingsService.Current.Fox.Scale);
            }
            return;
        }

        if (Slingshot.IsAiming)
            Slingshot.UpdateAim(x, y);
        else if (ChristmasSys.DraggedTree is not null)
            ChristmasSys.UpdateDrag(x, (float)Width);
        else
            SnowmanSys.UpdateDrag(x, y, (float)Width);
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;

        var pos = e.GetPosition(CanvasElement);
        float dx = (float)pos.X - _dragStartX;
        float dy = (float)pos.Y - _dragStartY;
        bool wasClickOnly = (dx * dx + dy * dy) < 36f;

        if (Slingshot.IsAiming)
            Slingshot.ReleaseAim();
        else if (ChristmasSys.DraggedTree is not null)
            ChristmasSys.EndDrag();
        else
            SnowmanSys.EndInteraction(_mouseVx, _mouseVy, wasClickOnly, WeatherSim.Pool, (float)Width, GetGroundY());

        _isDragging = false;
        CanvasElement.ReleaseMouseCapture();
    }

    private void OnMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var pos = e.GetPosition(CanvasElement);
        SnowmanSys.TryBeginInteraction(
            (float)pos.X, (float)pos.Y, (float)Width, GetGroundY(),
            _worldStateService.Current.Snowmen, WeatherSim.Accumulation, false, rightClick: true);
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        CompositionTarget.Rendering -= OnCompositionRendering;
        _weatherRenderer.Dispose();
        _entityRenderer.Dispose();
    }
}
