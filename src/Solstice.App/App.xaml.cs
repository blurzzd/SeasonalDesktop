using System.Windows;
using Solstice.App.Services;
using Solstice.App.Views;
using Solstice.Core.Services;

namespace Solstice.App;

public partial class App : System.Windows.Application
{
    public static AppServices Services { get; private set; } = null!;

    private SingleInstanceService? _singleInstance;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            AppLogger.Error("Unhandled UI exception", args.Exception);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                AppLogger.Error("Unhandled domain exception", ex);
        };

        _singleInstance = new SingleInstanceService();
        if (!_singleInstance.TryAcquirePrimary())
        {
            Shutdown();
            return;
        }

        AppLogger.Info("Solstice starting up...");
        Services = new AppServices();
        Services.ApplyTheme(Services.Settings.Current.Theme);

        // Ensure default Christmas tree exists on first run if Christmas is enabled
        if (Services.WorldState.Current.ChristmasTrees.Count == 0 && Services.Settings.Current.Christmas.Enabled)
        {
            Services.WorldState.Current.ChristmasTrees.Add(new Core.Models.ChristmasTreeState { XRatio = 0.84f });
            Services.WorldState.Save();
        }

        // Start desktop overlays
        Services.Overlays.Start();

        // Register global pause hotkey
        Services.Hotkeys.Register(Services.Settings.Current.PauseHotkey);
        Services.Hotkeys.HotkeyPressed += () => Dispatcher.Invoke(() =>
        {
            Services.Overlays.TogglePause();
            Services.Tray.UpdateState(Services.Settings.Current);
        });

        // Wire Tray icon actions
        Services.Tray.OpenDashboardRequested += () => Dispatcher.Invoke(ShowMainWindow);
        Services.Tray.TogglePauseRequested += () => Dispatcher.Invoke(() =>
        {
            Services.Overlays.TogglePause();
            Services.Tray.UpdateState(Services.Settings.Current);
        });
        Services.Tray.WeatherSelected += effect => Dispatcher.Invoke(() =>
        {
            Services.Settings.Current.ActiveEffect = effect;
            Services.Settings.Current.SeasonalAutomation.ManualOverride = true;
            Services.Settings.Save();
            Services.Tray.UpdateState(Services.Settings.Current);
        });
        Services.Tray.LaunchFireworksRequested += () => Dispatcher.Invoke(() => Services.Overlays.TriggerFireworks());
        Services.Tray.SummonSantaRequested += () => Dispatcher.Invoke(() => Services.Overlays.SummonSanta());
        Services.Tray.ToggleMuteRequested += () => Dispatcher.Invoke(() =>
        {
            Services.Settings.Current.Audio.Muted = !Services.Settings.Current.Audio.Muted;
            Services.Settings.Save();
            Services.Tray.UpdateState(Services.Settings.Current);
        });
        Services.Tray.ExitRequested += () => Dispatcher.Invoke(ExitApplication);
        Services.Tray.UpdateState(Services.Settings.Current);

        Services.Settings.SettingsChanged += s => Dispatcher.Invoke(() => Services.Tray.UpdateState(s));

        // Show gift dialog when user opens a daily gift on the desktop
        Services.Overlays.GiftOpened += reward => Dispatcher.Invoke(() =>
        {
            var dlg = new GiftDialog(reward);
            dlg.Show();
        });

        Services.Overlays.AchievementUnlocked += title => Dispatcher.Invoke(() =>
        {
            Services.Tray.ShowBalloon("Achievement Unlocked!", $"You earned: {title}");
        });

        _singleInstance.SecondInstanceActivated += () => Dispatcher.Invoke(ShowMainWindow);

        bool startMin = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase)) ||
                        Services.Settings.Current.StartMinimized;
        if (!startMin)
        {
            ShowMainWindow();
        }
    }

    public void ShowMainWindow()
    {
        if (_mainWindow is null)
        {
            _mainWindow = new MainWindow(Services);
            _mainWindow.Closed += (_, _) => _mainWindow = null;
        }
        _mainWindow.Show();
        if (_mainWindow.WindowState == WindowState.Minimized)
            _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
    }

    public void ExitApplication()
    {
        AppLogger.Info("Solstice shutting down.");
        Services?.WorldState.Save();
        Services?.Settings.Save();
        Services?.Dispose();
        _singleInstance?.Dispose();
        Shutdown();
    }
}
