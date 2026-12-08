using System.Runtime.InteropServices;
using System.Text;
using Solstice.Platform.Native;

namespace Solstice.Platform;

public sealed class FullscreenAndPowerMonitor
{
    private readonly uint _ownProcessId = (uint)Environment.ProcessId;
    private readonly StringBuilder _clsBuf = new(128);

    public bool IsFullscreenAppActive()
    {
        try
        {
            if (Win32Native.SHQueryUserNotificationState(out var state) == 0)
            {
                if (state == Win32Native.QUERY_USER_NOTIFICATION_STATE.QUNS_RUNNING_D3D_FULL_SCREEN ||
                    state == Win32Native.QUERY_USER_NOTIFICATION_STATE.QUNS_PRESENTATION_MODE)
                {
                    return true;
                }
            }

            nint fg = Win32Native.GetForegroundWindow();
            if (fg == nint.Zero)
                return false;

            Win32Native.GetWindowThreadProcessId(fg, out uint pid);
            if (pid == _ownProcessId)
                return false;

            _clsBuf.Clear();
            Win32Native.GetClassName(fg, _clsBuf, _clsBuf.Capacity);
            string cls = _clsBuf.ToString();
            if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
                return false;

            if (!Win32Native.GetWindowRect(fg, out var fgRect))
                return false;

            nint hMon = Win32Native.MonitorFromWindow(fg, Win32Native.MONITOR_DEFAULTTONEAREST);
            var mi = new Win32Native.MONITORINFOEX { cbSize = Marshal.SizeOf<Win32Native.MONITORINFOEX>() };
            if (!Win32Native.GetMonitorInfo(hMon, ref mi))
                return false;

            bool coversMonitor = fgRect.Left <= mi.rcMonitor.Left &&
                                 fgRect.Top <= mi.rcMonitor.Top &&
                                 fgRect.Right >= mi.rcMonitor.Right &&
                                 fgRect.Bottom >= mi.rcMonitor.Bottom;
            return coversMonitor;
        }
        catch
        {
            return false;
        }
    }

    public bool IsBatterySaverOrOnBattery(out bool batterySaverActive)
    {
        batterySaverActive = false;
        if (Win32Native.GetSystemPowerStatus(out var status))
        {
            batterySaverActive = status.SystemStatusFlag == 1;
            bool onBattery = status.ACLineStatus == 0;
            return batterySaverActive || onBattery;
        }
        return false;
    }

    public double GetIdleSeconds()
    {
        var info = new Win32Native.LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<Win32Native.LASTINPUTINFO>() };
        if (Win32Native.GetLastInputInfo(ref info))
        {
            uint elapsedMs = unchecked((uint)Environment.TickCount - info.dwTime);
            return elapsedMs / 1000.0;
        }
        return 0;
    }
}
