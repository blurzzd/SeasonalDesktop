using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Solstice.Core.Models;

namespace Solstice.App.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _pauseItem;
    private readonly ToolStripMenuItem _muteItem;

    public event Action? OpenDashboardRequested;
    public event Action? TogglePauseRequested;
    public event Action<WeatherEffectType>? WeatherSelected;
    public event Action? LaunchFireworksRequested;
    public event Action? SummonSantaRequested;
    public event Action? ToggleMuteRequested;
    public event Action? ExitRequested;

    public TrayIconService()
    {
        _notifyIcon = new NotifyIcon
        {
            Icon = CreateAppIcon(),
            Text = "Solstice — Seasonal Desktop",
            Visible = true
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Solstice Control Center", null, (_, _) => OpenDashboardRequested?.Invoke());
        menu.Items.Add(new ToolStripSeparator());

        _pauseItem = new ToolStripMenuItem("Pause Effects", null, (_, _) => TogglePauseRequested?.Invoke());
        menu.Items.Add(_pauseItem);

        var weatherMenu = new ToolStripMenuItem("Weather Effect");
        weatherMenu.DropDownItems.Add("Winter Snow", null, (_, _) => WeatherSelected?.Invoke(WeatherEffectType.WinterSnow));
        weatherMenu.DropDownItems.Add("Rain / Monsoon", null, (_, _) => WeatherSelected?.Invoke(WeatherEffectType.RainMonsoon));
        weatherMenu.DropDownItems.Add("Autumn Leaves", null, (_, _) => WeatherSelected?.Invoke(WeatherEffectType.AutumnLeaves));
        weatherMenu.DropDownItems.Add("Spring Cherry Blossoms", null, (_, _) => WeatherSelected?.Invoke(WeatherEffectType.SpringBlossoms));
        weatherMenu.DropDownItems.Add("Fireworks", null, (_, _) => WeatherSelected?.Invoke(WeatherEffectType.Fireworks));
        weatherMenu.DropDownItems.Add(new ToolStripSeparator());
        weatherMenu.DropDownItems.Add("None (Clear)", null, (_, _) => WeatherSelected?.Invoke(WeatherEffectType.None));
        menu.Items.Add(weatherMenu);

        menu.Items.Add("Launch Fireworks", null, (_, _) => LaunchFireworksRequested?.Invoke());
        menu.Items.Add("Summon Santa Sleigh", null, (_, _) => SummonSantaRequested?.Invoke());

        _muteItem = new ToolStripMenuItem("Mute Audio", null, (_, _) => ToggleMuteRequested?.Invoke());
        menu.Items.Add(_muteItem);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit Solstice", null, (_, _) => ExitRequested?.Invoke());

        _notifyIcon.ContextMenuStrip = menu;
        _notifyIcon.DoubleClick += (_, _) => OpenDashboardRequested?.Invoke();
    }

    public void UpdateState(AppSettings settings)
    {
        _pauseItem.Text = settings.IsPaused ? "Resume Effects" : "Pause Effects";
        _muteItem.Text = settings.Audio.Muted ? "Unmute Audio" : "Mute Audio";
        _notifyIcon.Text = settings.IsPaused
            ? "Solstice (Paused)"
            : $"Solstice — {settings.ActiveEffect}";
    }

    public void ShowBalloon(string title, string message)
    {
        try
        {
            _notifyIcon.ShowBalloonTip(2500, title, message, ToolTipIcon.Info);
        }
        catch { }
    }

    public static Icon CreateAppIcon()
    {
        // Prefer the real application icon embedded in Solstice.exe
        try
        {
            string? exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                var embedded = Icon.ExtractAssociatedIcon(exe);
                if (embedded is not null)
                    return new Icon(embedded, SystemInformation.SmallIconSize);
            }
        }
        catch { }

        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var bgBrush = new LinearGradientBrush(
                new Rectangle(0, 0, 32, 32),
                Color.FromArgb(255, 28, 78, 152),
                Color.FromArgb(255, 76, 172, 232),
                LinearGradientMode.ForwardDiagonal);
            g.FillEllipse(bgBrush, 1, 1, 30, 30);

            using var pen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3.0;
                float x2 = 16f + (float)Math.Cos(a) * 10.5f;
                float y2 = 16f + (float)Math.Sin(a) * 10.5f;
                g.DrawLine(pen, 16f, 16f, x2, y2);
            }
            using var dot = new SolidBrush(Color.FromArgb(255, 255, 224, 115));
            g.FillEllipse(dot, 13, 13, 6, 6);
        }

        nint hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
