using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Solstice.Core.Models;
using Solstice.Core.Services;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace Solstice.App.Views;

public sealed class SettingsPage : UserControl
{
    public SettingsPage(AppServices services)
    {
        var s = services.Settings.Current;
        var scroll = UiHelpers.CreatePageScroll(out var root, "Settings", "Startup, performance optimization, multi-monitor layout, audio, and seasonal automation.");

        // General & Startup
        var gen = new StackPanel();
        gen.Children.Add(UiHelpers.SectionHeader("General & Startup"));
        gen.Children.Add(UiHelpers.CreateToggleRow("Start with Windows", "Launch Solstice automatically in the background when you sign in", services.Startup.IsEnabled(), v =>
        {
            s.StartWithWindows = v;
            services.Startup.SetEnabled(v);
            services.Settings.Save();
        }));
        gen.Children.Add(UiHelpers.CreateToggleRow("Minimize to System Tray on Close", "Keep desktop effects running in the background when closing this window", s.MinimizeToTray, v => { s.MinimizeToTray = v; services.Settings.Save(); }));
        gen.Children.Add(UiHelpers.CreateToggleRow("Interact with Desktop Windows", "Snow and leaves accumulate on and slide off moving windows", s.InteractWithWindows, v => { s.InteractWithWindows = v; services.Settings.Save(); }));
        gen.Children.Add(UiHelpers.CreateToggleRow("Interact with Windows 11 Taskbar", "Snow, leaves, Ember, trees, and snowplough rest on the taskbar", s.InteractWithTaskbar, v => { s.InteractWithTaskbar = v; services.Settings.Save(); }));
        gen.Children.Add(UiHelpers.CreateComboRow("Application Theme", s.Theme, v =>
        {
            s.Theme = v;
            services.ApplyTheme(v);
            services.Settings.Save();
        }));

        // Global Hotkey Row
        var hkPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 4) };
        hkPanel.Children.Add(new TextBlock { Text = "Global Pause Hotkey:", Width = 180, VerticalAlignment = VerticalAlignment.Center });
        var hkBox = new TextBox { Text = s.PauseHotkey, Width = 180, Margin = new Thickness(0, 0, 8, 0) };
        hkPanel.Children.Add(hkBox);
        hkPanel.Children.Add(UiHelpers.ActionButton("Apply Hotkey", () =>
        {
            s.PauseHotkey = hkBox.Text.Trim();
            services.Hotkeys.Register(s.PauseHotkey);
            services.Settings.Save();
        }));
        gen.Children.Add(hkPanel);
        root.Children.Add(UiHelpers.CreateCard(gen));

        // Audio Settings
        var audio = new StackPanel();
        audio.Children.Add(UiHelpers.SectionHeader("Audio & Ambient Sounds"));
        audio.Children.Add(UiHelpers.CreateToggleRow("Enable Environmental Audio", "Off by default; plays gentle procedural ambient soundscapes and SFX", s.Audio.Enabled, v => { s.Audio.Enabled = v; services.Settings.Save(); }));
        audio.Children.Add(UiHelpers.CreateToggleRow("Mute All Audio", "Quickly silence all ambience and sound effects", s.Audio.Muted, v => { s.Audio.Muted = v; services.Settings.Save(); }));
        audio.Children.Add(UiHelpers.CreateSliderRow("Master Volume", 0.0, 1.0, s.Audio.MasterVolume, "P0", v => { s.Audio.MasterVolume = (float)v; services.Settings.Save(); }));
        root.Children.Add(UiHelpers.CreateCard(audio));

        // Performance & Power
        var perf = new StackPanel();
        perf.Children.Add(UiHelpers.SectionHeader("Performance & Refresh Rate"));
        perf.Children.Add(UiHelpers.CreateComboRow("Quality Preset", s.Performance.Quality, v => { s.Performance.Quality = v; services.Settings.Save(); }));

        // Refresh Rate / Target FPS selector (30, 60, 120, 144, 165, 240 Hz)
        var fpsGrid = new Grid { Margin = new Thickness(0, 4, 0, 8) };
        fpsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        fpsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        fpsGrid.Children.Add(new TextBlock { Text = "Target Refresh Rate", VerticalAlignment = VerticalAlignment.Center, FontSize = 13 });
        int[] fpsOptions = { 30, 60, 120, 144, 165, 240 };
        var fpsCombo = new ComboBox
        {
            ItemsSource = fpsOptions.Select(f => $"{f} Hz").ToList(),
            SelectedIndex = Math.Max(0, Array.IndexOf(fpsOptions, s.Performance.TargetFps))
        };
        fpsCombo.SelectionChanged += (_, _) =>
        {
            if (fpsCombo.SelectedIndex >= 0 && fpsCombo.SelectedIndex < fpsOptions.Length)
            {
                s.Performance.TargetFps = fpsOptions[fpsCombo.SelectedIndex];
                services.Settings.Save();
            }
        };
        Grid.SetColumn(fpsCombo, 1);
        fpsGrid.Children.Add(fpsCombo);
        perf.Children.Add(fpsGrid);

        perf.Children.Add(UiHelpers.CreateSliderRow("Max Particles", 100, 900, s.Performance.MaxParticles, "F0", v => { s.Performance.MaxParticles = (int)v; services.Settings.Save(); }));
        perf.Children.Add(UiHelpers.CreateToggleRow("Pause During Fullscreen Apps & Games", "Automatically suspends overlays and audio when fullscreen games/video run", s.Performance.PauseOnFullscreen, v => { s.Performance.PauseOnFullscreen = v; services.Settings.Save(); }));
        perf.Children.Add(UiHelpers.CreateToggleRow("Battery-Saving Mode", "Automatically reduce FPS and particle counts on battery / Battery Saver", s.Performance.ReduceOnBatterySaver, v => { s.Performance.ReduceOnBatterySaver = v; services.Settings.Save(); }));
        perf.Children.Add(UiHelpers.CreateToggleRow("Reduce Animations When Idle", "Throttle animations after 3 minutes of inactivity", s.Performance.ReduceOnIdle, v => { s.Performance.ReduceOnIdle = v; services.Settings.Save(); }));
        root.Children.Add(UiHelpers.CreateCard(perf));

        // Multi-Monitor Configuration
        var monPanel = new StackPanel();
        monPanel.Children.Add(UiHelpers.SectionHeader("Multi-Monitor Configuration"));
        var monitors = services.Monitors.GetMonitors();
        foreach (var mon in monitors)
        {
            var m = mon;
            bool enabled = !s.DisabledMonitorIds.Contains(m.DeviceId);
            monPanel.Children.Add(UiHelpers.CreateToggleRow(m.FriendlyName, $"DPI Scale: {m.DpiScale:P0}", enabled, v =>
            {
                if (v) s.DisabledMonitorIds.Remove(m.DeviceId);
                else if (!s.DisabledMonitorIds.Contains(m.DeviceId)) s.DisabledMonitorIds.Add(m.DeviceId);
                services.Settings.Save();
                services.Overlays.RebuildOverlays();
            }));
        }
        root.Children.Add(UiHelpers.CreateCard(monPanel));

        // Seasonal Automation
        var auto = new StackPanel();
        auto.Children.Add(UiHelpers.SectionHeader("Seasonal Automation"));
        auto.Children.Add(UiHelpers.CreateToggleRow("Automatic Seasonal Switching", "Automatically switch weather and Christmas mode based on calendar dates", s.SeasonalAutomation.Enabled, v =>
        {
            s.SeasonalAutomation.Enabled = v;
            if (v) s.SeasonalAutomation.ManualOverride = false;
            services.Seasonal.ApplyIfEnabled(s, DateTime.Now);
            services.Settings.Save();
        }));
        auto.Children.Add(UiHelpers.CreateToggleRow("Manual Override Active", "Keep your manually selected weather effect even when automation is enabled", s.SeasonalAutomation.ManualOverride, v => { s.SeasonalAutomation.ManualOverride = v; services.Settings.Save(); }));
        auto.Children.Add(UiHelpers.CreateSliderRow("Winter Start Month", 1, 12, s.SeasonalAutomation.WinterStartMonth, "F0", v => { s.SeasonalAutomation.WinterStartMonth = (int)v; services.Settings.Save(); }));
        auto.Children.Add(UiHelpers.CreateSliderRow("Spring Start Month", 1, 12, s.SeasonalAutomation.SpringStartMonth, "F0", v => { s.SeasonalAutomation.SpringStartMonth = (int)v; services.Settings.Save(); }));
        auto.Children.Add(UiHelpers.CreateSliderRow("Autumn Start Month", 1, 12, s.SeasonalAutomation.AutumnStartMonth, "F0", v => { s.SeasonalAutomation.AutumnStartMonth = (int)v; services.Settings.Save(); }));
        root.Children.Add(UiHelpers.CreateCard(auto));

        // Maintenance
        var maint = new StackPanel();
        maint.Children.Add(UiHelpers.SectionHeader("Maintenance & Diagnostics"));
        var wrap = new WrapPanel();
        wrap.Children.Add(UiHelpers.ActionButton("Open Logs & Data Folder", () =>
        {
            AppPaths.EnsureDirectories();
            Process.Start(new ProcessStartInfo { FileName = AppPaths.DataRoot, UseShellExecute = true });
        }));
        wrap.Children.Add(UiHelpers.ActionButton("Reset All Settings", () =>
        {
            services.Settings.ResetToDefaults();
            services.ApplyTheme(services.Settings.Current.Theme);
            services.Overlays.RebuildOverlays();
        }));
        wrap.Children.Add(UiHelpers.ActionButton("Exit Solstice Completely", () =>
        {
            ((App)System.Windows.Application.Current).ExitApplication();
        }));
        maint.Children.Add(wrap);
        root.Children.Add(UiHelpers.CreateCard(maint));

        Content = scroll;
    }
}
