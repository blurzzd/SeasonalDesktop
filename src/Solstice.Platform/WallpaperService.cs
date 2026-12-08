using System.IO;
using System.Runtime.InteropServices;
using Solstice.Core.Services;
using Solstice.Platform.Native;

namespace Solstice.Platform;

public sealed class WallpaperService
{
    public bool ApplyWallpaper(string imagePath, string? monitorDeviceId = null)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            return false;

        string fullPath = Path.GetFullPath(imagePath);

        try
        {
            var comObj = new DesktopWallpaperClass();
            var desktopWallpaper = (IDesktopWallpaper)comObj;
            desktopWallpaper.SetPosition(DesktopWallpaperPosition.Fill);

            if (string.IsNullOrWhiteSpace(monitorDeviceId) || monitorDeviceId.Equals("ALL", StringComparison.OrdinalIgnoreCase))
            {
                desktopWallpaper.SetWallpaper(null, fullPath);
            }
            else
            {
                uint count = desktopWallpaper.GetMonitorDevicePathCount();
                bool applied = false;
                for (uint i = 0; i < count; i++)
                {
                    string id = desktopWallpaper.GetMonitorDevicePathAt(i);
                    if (id.Equals(monitorDeviceId, StringComparison.OrdinalIgnoreCase))
                    {
                        desktopWallpaper.SetWallpaper(id, fullPath);
                        applied = true;
                        break;
                    }
                }
                if (!applied)
                    desktopWallpaper.SetWallpaper(null, fullPath);
            }

            Marshal.ReleaseComObject(comObj);
            AppLogger.Info($"Applied wallpaper '{fullPath}' to monitor '{monitorDeviceId ?? "ALL"}'.");
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"IDesktopWallpaper COM failed ({ex.Message}); falling back to SystemParametersInfo.");
            return Win32Native.SystemParametersInfo(
                Win32Native.SPI_SETDESKWALLPAPER,
                0,
                fullPath,
                Win32Native.SPIF_UPDATEINIFILE | Win32Native.SPIF_SENDCHANGE);
        }
    }

    public List<(string Id, string Label)> GetWallpaperMonitors()
    {
        var list = new List<(string, string)> { ("ALL", "All Monitors") };
        try
        {
            var comObj = new DesktopWallpaperClass();
            var dw = (IDesktopWallpaper)comObj;
            uint count = dw.GetMonitorDevicePathCount();
            for (uint i = 0; i < count; i++)
            {
                string id = dw.GetMonitorDevicePathAt(i);
                list.Add((id, $"Monitor {i + 1}"));
            }
            Marshal.ReleaseComObject(comObj);
        }
        catch { }
        return list;
    }
}
