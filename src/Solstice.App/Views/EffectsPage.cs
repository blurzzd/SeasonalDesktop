using System.Windows.Controls;
using Solstice.Core.Models;
using Wpf.Ui.Controls;

namespace Solstice.App.Views;

public sealed class EffectsPage : UserControl
{
    private readonly AppServices _services;
    private readonly StackPanel _configHost = new();
    private WeatherEffectType _selectedTab;

    public EffectsPage(AppServices services)
    {
        _services = services;
        _selectedTab = services.Settings.Current.ActiveEffect == WeatherEffectType.None
            ? WeatherEffectType.WinterSnow
            : services.Settings.Current.ActiveEffect;

        var scroll = UiHelpers.CreatePageScroll(out var root, "Weather Effects", "Configure all five independent seasonal weather engines.");

        var tabBar = new WrapPanel();
        foreach (var (name, type) in new[]
        {
            ("Winter Snow", WeatherEffectType.WinterSnow),
            ("Rain / Monsoon", WeatherEffectType.RainMonsoon),
            ("Autumn Leaves", WeatherEffectType.AutumnLeaves),
            ("Cherry Blossoms", WeatherEffectType.SpringBlossoms),
            ("Fireworks", WeatherEffectType.Fireworks)
        })
        {
            tabBar.Children.Add(UiHelpers.ActionButton(name, () =>
            {
                _selectedTab = type;
                _services.Settings.Current.ActiveEffect = type;
                _services.Settings.Current.SeasonalAutomation.ManualOverride = true;
                _services.Settings.Save();
                RenderConfig();
            }, ControlAppearance.Primary));
        }
        root.Children.Add(UiHelpers.CreateCard(tabBar));
        root.Children.Add(_configHost);

        Content = scroll;
        RenderConfig();
    }

    private void RenderConfig()
    {
        _configHost.Children.Clear();
        var s = _services.Settings.Current;
        var panel = new StackPanel();

        switch (_selectedTab)
        {
            case WeatherEffectType.WinterSnow:
                panel.Children.Add(UiHelpers.SectionHeader("Winter Snow Configuration"));
                panel.Children.Add(UiHelpers.CreateSliderRow("Snowfall Intensity", 0.1, 1.0, s.Snow.Intensity, "P0", v => { s.Snow.Intensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Wind Speed", -1.0, 1.0, s.Snow.WindSpeed, "F2", v => { s.Snow.WindSpeed = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Particle Density", 0.2, 1.0, s.Snow.ParticleDensity, "P0", v => { s.Snow.ParticleDensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Animation Speed", 0.3, 2.0, s.Snow.AnimationSpeed, "F2", v => { s.Snow.AnimationSpeed = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Accumulation Rate", 0.1, 1.5, s.Snow.AccumulationRate, "F2", v => { s.Snow.AccumulationRate = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Ambient Sound Volume", 0.0, 1.0, s.Snow.SoundVolume, "P0", v => { s.Snow.SoundVolume = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Snow Accumulation", "Build snowdrifts on windows and the taskbar", s.Snow.AccumulationEnabled, v => { s.Snow.AccumulationEnabled = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Gradual Snow Melting", "Slowly melt accumulated snow over time", s.Snow.MeltingEnabled, v => { s.Snow.MeltingEnabled = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Interactive Snow Particles", "Swirl snowflakes and scatter drifts with the cursor", s.Snow.InteractiveParticles, v => { s.Snow.InteractiveParticles = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.ActionButton("Clear Accumulated Snow", () => _services.Overlays.ClearSnow()));
                break;

            case WeatherEffectType.RainMonsoon:
                panel.Children.Add(UiHelpers.SectionHeader("Rain / Monsoon Configuration"));
                panel.Children.Add(UiHelpers.CreateComboRow("Weather Preset", s.Rain.Preset, v => { s.Rain.Preset = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Rain Intensity", 0.1, 1.0, s.Rain.Intensity, "P0", v => { s.Rain.Intensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Wind Angle", -1.0, 1.0, s.Rain.WindSpeed, "F2", v => { s.Rain.WindSpeed = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Particle Density", 0.2, 1.0, s.Rain.ParticleDensity, "P0", v => { s.Rain.ParticleDensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Animation Speed", 0.4, 2.0, s.Rain.AnimationSpeed, "F2", v => { s.Rain.AnimationSpeed = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Rain Sound Volume", 0.0, 1.0, s.Rain.SoundVolume, "P0", v => { s.Rain.SoundVolume = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Window Splashes", "Splash water droplets off desktop window boundaries", s.Rain.SplashesEnabled, v => { s.Rain.SplashesEnabled = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Virtual Glass Droplets", "Droplets sliding down the screen surface", s.Rain.GlassDropletsEnabled, v => { s.Rain.GlassDropletsEnabled = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Occasional Lightning Flashes", "Brief atmospheric flashes during normal/heavy rain", s.Rain.LightningEnabled, v => { s.Rain.LightningEnabled = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Thunder Sound Effects", "Play distant thunder when audio is enabled", s.Rain.ThunderSoundEnabled, v => { s.Rain.ThunderSoundEnabled = v; _services.Settings.Save(); }));
                break;

            case WeatherEffectType.AutumnLeaves:
                panel.Children.Add(UiHelpers.SectionHeader("Autumn Leaves Configuration"));
                panel.Children.Add(UiHelpers.CreateComboRow("Color Theme", s.Autumn.Theme, v => { s.Autumn.Theme = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Leaf Fall Intensity", 0.1, 1.0, s.Autumn.Intensity, "P0", v => { s.Autumn.Intensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Wind Speed", -1.0, 1.0, s.Autumn.WindSpeed, "F2", v => { s.Autumn.WindSpeed = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Particle Density", 0.2, 1.0, s.Autumn.ParticleDensity, "P0", v => { s.Autumn.ParticleDensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Animation Speed", 0.3, 2.0, s.Autumn.AnimationSpeed, "F2", v => { s.Autumn.AnimationSpeed = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Ambient Sound Volume", 0.0, 1.0, s.Autumn.SoundVolume, "P0", v => { s.Autumn.SoundVolume = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Accumulate Along Windows & Taskbar", "Leaves rest along window edges and taskbar", s.Autumn.AccumulationEnabled, v => { s.Autumn.AccumulationEnabled = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Scatter on Mouse Movement", "Brush leaves away when moving the cursor through them", s.Autumn.MouseScatterEnabled, v => { s.Autumn.MouseScatterEnabled = v; _services.Settings.Save(); }));
                break;

            case WeatherEffectType.SpringBlossoms:
                panel.Children.Add(UiHelpers.SectionHeader("Spring Cherry Blossoms Configuration"));
                panel.Children.Add(UiHelpers.CreateComboRow("Spring Theme", s.Spring.Theme, v => { s.Spring.Theme = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Blossom Intensity", 0.1, 1.0, s.Spring.Intensity, "P0", v => { s.Spring.Intensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Wind Breeze", -1.0, 1.0, s.Spring.WindSpeed, "F2", v => { s.Spring.WindSpeed = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Particle Density", 0.2, 1.0, s.Spring.ParticleDensity, "P0", v => { s.Spring.ParticleDensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Animation Speed", 0.3, 2.0, s.Spring.AnimationSpeed, "F2", v => { s.Spring.AnimationSpeed = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Birdsong Volume", 0.0, 1.0, s.Spring.SoundVolume, "P0", v => { s.Spring.SoundVolume = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Temporary Window Accumulation", "Petals gather gently and drift away", s.Spring.AccumulationEnabled, v => { s.Spring.AccumulationEnabled = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Scatter on Cursor", "Petals swirl when touched by your pointer", s.Spring.MouseScatterEnabled, v => { s.Spring.MouseScatterEnabled = v; _services.Settings.Save(); }));
                break;

            case WeatherEffectType.Fireworks:
                panel.Children.Add(UiHelpers.SectionHeader("Fireworks Configuration"));
                panel.Children.Add(UiHelpers.CreateComboRow("Explosion Pattern", s.Fireworks.Pattern, v => { s.Fireworks.Pattern = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Launch Intensity", 0.1, 1.0, s.Fireworks.Intensity, "P0", v => { s.Fireworks.Intensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Spark Density", 0.3, 1.0, s.Fireworks.ParticleDensity, "P0", v => { s.Fireworks.ParticleDensity = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Animation Speed", 0.5, 1.8, s.Fireworks.AnimationSpeed, "F2", v => { s.Fireworks.AnimationSpeed = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Auto Interval (sec)", 1, 12, s.Fireworks.AutoLaunchIntervalSeconds, "F0", v => { s.Fireworks.AutoLaunchIntervalSeconds = (int)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Firework SFX Volume", 0.0, 1.0, s.Fireworks.SoundVolume, "P0", v => { s.Fireworks.SoundVolume = (float)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Automatic Fireworks", "Continuously launch fireworks across the desktop", s.Fireworks.AutoLaunchEnabled, v => { s.Fireworks.AutoLaunchEnabled = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateToggleRow("Scheduled Evening Mode", $"Only auto-launch during hour {s.Fireworks.ScheduledHour}:00", s.Fireworks.ScheduledModeEnabled, v => { s.Fireworks.ScheduledModeEnabled = v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.CreateSliderRow("Scheduled Hour (0-23)", 0, 23, s.Fireworks.ScheduledHour, "F0", v => { s.Fireworks.ScheduledHour = (int)v; _services.Settings.Save(); }));
                panel.Children.Add(UiHelpers.ActionButton("Launch Fireworks Now!", () => _services.Overlays.TriggerFireworks(), ControlAppearance.Primary));
                break;
        }

        _configHost.Children.Add(UiHelpers.CreateCard(panel));
    }
}
