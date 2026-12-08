using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SkiaSharp;
using SkiaSharp.Views.Desktop;
using SkiaSharp.Views.WPF;
using Solstice.Core.Models;
using Solstice.Engine.Rendering;
using Solstice.Engine.Simulation;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace Solstice.App.Views;

public sealed class DashboardPage : UserControl
{
    private readonly AppServices _services;
    private readonly Action<string> _navigate;
    private readonly WeatherSimulation _previewSim = new();
    private readonly WeatherRenderer _previewRenderer = new();
    private readonly SKElement _previewCanvas;
    private readonly DispatcherTimer _previewTimer;
    private readonly TextBlock _seasonText;
    private readonly TextBlock _effectText;

    public DashboardPage(AppServices services, Action<string> navigate)
    {
        _services = services;
        _navigate = navigate;

        var scroll = UiHelpers.CreatePageScroll(out var root, "Dashboard", "Overview and instant control of your living Windows 11 desktop.");

        // Top Live Preview + Status Card
        var heroGrid = new Grid();
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(300) });

        var statusStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        _seasonText = new TextBlock { FontSize = 13, Opacity = 0.72 };
        _effectText = new TextBlock { FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 0, 12) };
        statusStack.Children.Add(_seasonText);
        statusStack.Children.Add(_effectText);

        var s = _services.Settings.Current;
        statusStack.Children.Add(UiHelpers.CreateToggleRow("Desktop Effects Enabled", "Master switch for all desktop overlays", s.EffectsEnabled, v =>
        {
            _services.Settings.Current.EffectsEnabled = v;
            _services.Settings.Save();
            RefreshLabels();
        }));
        statusStack.Children.Add(UiHelpers.CreateToggleRow("Pause All Animations", $"Instant pause (Hotkey: {s.PauseHotkey})", s.IsPaused, v =>
        {
            _services.Settings.Current.IsPaused = v;
            _services.Settings.Save();
            RefreshLabels();
        }));

        _previewCanvas = new SKElement { Height = 155 };
        _previewCanvas.PaintSurface += OnPreviewPaint;
        var previewBorder = new Border
        {
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = _previewCanvas
        };

        Grid.SetColumn(statusStack, 0);
        Grid.SetColumn(previewBorder, 1);
        heroGrid.Children.Add(statusStack);
        heroGrid.Children.Add(previewBorder);
        root.Children.Add(UiHelpers.CreateCard(heroGrid));

        // Quick Weather Switcher
        var weatherStack = new StackPanel();
        weatherStack.Children.Add(UiHelpers.SectionHeader("Quick Weather Switcher"));
        var wrap = new WrapPanel();
        foreach (var (label, effect, season) in new[]
        {
            ("Winter Snow", WeatherEffectType.WinterSnow, SeasonType.Winter),
            ("Rain / Monsoon", WeatherEffectType.RainMonsoon, SeasonType.Spring),
            ("Autumn Leaves", WeatherEffectType.AutumnLeaves, SeasonType.Autumn),
            ("Cherry Blossoms", WeatherEffectType.SpringBlossoms, SeasonType.Spring),
            ("Fireworks", WeatherEffectType.Fireworks, SeasonType.Summer),
            ("Clear (None)", WeatherEffectType.None, s.ActiveSeason)
        })
        {
            wrap.Children.Add(UiHelpers.ActionButton(label, () =>
            {
                _services.Settings.Current.ActiveEffect = effect;
                _services.Settings.Current.ActiveSeason = season;
                _services.Settings.Current.SeasonalAutomation.ManualOverride = true;
                _services.Settings.Save();
                _previewSim.Pool.ClearAll();
                RefreshLabels();
            }, ControlAppearance.Primary));
        }
        weatherStack.Children.Add(wrap);

        weatherStack.Children.Add(UiHelpers.CreateSliderRow("Current Intensity", 0.1, 1.0, GetActiveIntensity(), "P0", v =>
        {
            SetActiveIntensity((float)v);
            _services.Settings.Save();
        }));
        root.Children.Add(UiHelpers.CreateCard(weatherStack));

        // Quick Actions Card
        var actionsStack = new StackPanel();
        actionsStack.Children.Add(UiHelpers.SectionHeader("Quick Actions"));
        var actionWrap = new WrapPanel();
        actionWrap.Children.Add(UiHelpers.ActionButton("Launch Fireworks", () => _services.Overlays.TriggerFireworks()));
        actionWrap.Children.Add(UiHelpers.ActionButton("Summon Santa Sleigh", () => _services.Overlays.SummonSanta()));
        actionWrap.Children.Add(UiHelpers.ActionButton("Build Snowman", () => _services.Overlays.BuildSnowman()));
        actionWrap.Children.Add(UiHelpers.ActionButton("Run Snowplough", () => _services.Overlays.TriggerSnowplough()));
        actionWrap.Children.Add(UiHelpers.ActionButton("Clear Snow / Leaves", () => _services.Overlays.ClearSnow()));
        actionWrap.Children.Add(UiHelpers.ActionButton("Open Settings", () => _navigate("Settings")));
        actionsStack.Children.Add(actionWrap);
        root.Children.Add(UiHelpers.CreateCard(actionsStack));

        Content = scroll;
        RefreshLabels();

        _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _previewTimer.Tick += (_, _) =>
        {
            if (IsVisible)
            {
                _previewSim.Update(0.033f, 300f, 155f, _services.Settings.Current, Array.Empty<SurfaceRect>(), -999, -999, 0, 0, 0.35f);
                _previewCanvas.InvalidateVisual();
            }
        };
        _previewTimer.Start();
        Unloaded += (_, _) => _previewTimer.Stop();
        Loaded += (_, _) => { RefreshLabels(); _previewTimer.Start(); };
    }

    private void RefreshLabels()
    {
        var s = _services.Settings.Current;
        _seasonText.Text = $"CURRENT SEASON: {s.ActiveSeason.ToString().ToUpperInvariant()}";
        _effectText.Text = !s.EffectsEnabled ? "Effects Disabled" : s.IsPaused ? $"{s.ActiveEffect} (Paused)" : s.ActiveEffect.ToString();
    }

    private float GetActiveIntensity() => _services.Settings.Current.ActiveEffect switch
    {
        WeatherEffectType.WinterSnow => _services.Settings.Current.Snow.Intensity,
        WeatherEffectType.RainMonsoon => _services.Settings.Current.Rain.Intensity,
        WeatherEffectType.AutumnLeaves => _services.Settings.Current.Autumn.Intensity,
        WeatherEffectType.SpringBlossoms => _services.Settings.Current.Spring.Intensity,
        WeatherEffectType.Fireworks => _services.Settings.Current.Fireworks.Intensity,
        _ => 0.5f
    };

    private void SetActiveIntensity(float v)
    {
        var s = _services.Settings.Current;
        switch (s.ActiveEffect)
        {
            case WeatherEffectType.WinterSnow: s.Snow.Intensity = v; break;
            case WeatherEffectType.RainMonsoon: s.Rain.Intensity = v; break;
            case WeatherEffectType.AutumnLeaves: s.Autumn.Intensity = v; break;
            case WeatherEffectType.SpringBlossoms: s.Spring.Intensity = v; break;
            case WeatherEffectType.Fireworks: s.Fireworks.Intensity = v; break;
        }
    }

    private void OnPreviewPaint(object? sender, SKPaintSurfaceEventArgs e)
    {
        var c = e.Surface.Canvas;
        using var bg = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(0, 0), new SKPoint(0, e.Info.Height),
                new[] { new SKColor(14, 24, 48), new SKColor(28, 52, 86) },
                SKShaderTileMode.Clamp)
        };
        c.DrawRect(0, 0, e.Info.Width, e.Info.Height, bg);

        c.Scale(e.Info.Width / 300f, e.Info.Height / 155f);
        _previewRenderer.Render(c, 300f, 155f, _previewSim, _services.Settings.Current);
    }
}
