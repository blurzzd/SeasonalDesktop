using System.ComponentModel;
using System.Windows;
using Wpf.Ui.Controls;

namespace Solstice.App.Views;

public partial class MainWindow : FluentWindow
{
    private readonly AppServices _services;
    private readonly Dictionary<string, FrameworkElement> _pages = new();
    private readonly List<Wpf.Ui.Controls.Button> _navButtons;

    public MainWindow(AppServices services)
    {
        InitializeComponent();
        _services = services;
        _navButtons = new List<Wpf.Ui.Controls.Button>
        {
            NavDashboard, NavEffects, NavCharacters, NavSeasonal, NavWallpapers, NavMiniGames, NavSettings
        };

        _services.Overlays.StatusUpdated += () => Dispatcher.Invoke(UpdateSidebarStatus);
        Navigate("Dashboard");
        UpdateSidebarStatus();
    }

    public void Navigate(string key)
    {
        if (!_pages.TryGetValue(key, out var page))
        {
            page = key switch
            {
                "Dashboard" => new DashboardPage(_services, Navigate),
                "Effects" => new EffectsPage(_services),
                "Characters" => new CharactersPage(_services),
                "Seasonal" => new SeasonalEventsPage(_services),
                "Wallpapers" => new WallpapersPage(_services),
                "MiniGames" => new MiniGamesPage(_services),
                "Settings" => new SettingsPage(_services),
                _ => new DashboardPage(_services, Navigate)
            };
            _pages[key] = page;
        }

        PageHost.Content = page;

        foreach (var btn in _navButtons)
        {
            btn.Appearance = (btn.Tag as string) == key ? ControlAppearance.Primary : ControlAppearance.Transparent;
        }
    }

    private void OnNavClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is string key)
            Navigate(key);
    }

    private void UpdateSidebarStatus()
    {
        var s = _services.Settings.Current;
        SidebarStatusText.Text = !s.EffectsEnabled
            ? "Effects Disabled"
            : s.IsPaused
                ? "Paused"
                : $"Active: {s.ActiveEffect}";

        string sub = _services.Overlays.IsFullscreenPaused
            ? "Auto-paused (Fullscreen)"
            : _services.Overlays.IsPowerThrottled
                ? "Battery Saver Active"
                : _services.Overlays.IsIdleThrottled
                    ? "Idle Power Mode"
                    : $"{s.Performance.TargetFps} FPS • {s.Performance.Quality}";
        SidebarSubText.Text = sub;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_services.Settings.Current.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnClosing(e);
        ((App)System.Windows.Application.Current).ExitApplication();
    }
}
