using System.Runtime.InteropServices;
using Solstice.Core.Models;
using Solstice.Platform.Native;

namespace Solstice.Platform;

public sealed class MonitorManager
{
    public List<MonitorInfoModel> GetMonitors()
    {
        var result = new List<MonitorInfoModel>();
        int index = 1;

        Win32Native.EnumDisplayMonitors(nint.Zero, nint.Zero, (nint hMonitor, nint _, ref Win32Native.RECT _, nint _) =>
        {
            var info = new Win32Native.MONITORINFOEX
            {
                cbSize = Marshal.SizeOf<Win32Native.MONITORINFOEX>()
            };

            if (Win32Native.GetMonitorInfo(hMonitor, ref info))
            {
                float scale = 1.0f;
                try
                {
                    if (Win32Native.GetDpiForMonitor(hMonitor, Win32Native.MDT_EFFECTIVE_DPI, out uint dpiX, out _) == 0 && dpiX > 0)
                    {
                        scale = dpiX / 96.0f;
                    }
                }
                catch { }

                bool isPrimary = (info.dwFlags & 1) != 0;
                result.Add(new MonitorInfoModel
                {
                    DeviceId = string.IsNullOrWhiteSpace(info.szDevice) ? $"DISPLAY_{index}" : info.szDevice,
                    FriendlyName = isPrimary
                        ? $"Display {index} (Primary — {info.rcMonitor.Width}x{info.rcMonitor.Height})"
                        : $"Display {index} ({info.rcMonitor.Width}x{info.rcMonitor.Height})",
                    IsPrimary = isPrimary,
                    BoundsLeft = info.rcMonitor.Left,
                    BoundsTop = info.rcMonitor.Top,
                    BoundsWidth = info.rcMonitor.Width,
                    BoundsHeight = info.rcMonitor.Height,
                    WorkLeft = info.rcWork.Left,
                    WorkTop = info.rcWork.Top,
                    WorkWidth = info.rcWork.Width,
                    WorkHeight = info.rcWork.Height,
                    DpiScale = scale
                });
                index++;
            }
            return true;
        }, nint.Zero);

        return result;
    }
}
