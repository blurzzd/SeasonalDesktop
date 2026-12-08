using System.Runtime.InteropServices;
using System.Text;
using Solstice.Core.Models;
using Solstice.Platform.Native;

namespace Solstice.Platform;

/// <summary>
/// Tracks visible desktop windows and Windows 11 taskbars at 60Hz, computing monitor-local surface rects
/// and exact per-frame movement velocity so snow and leaves stay locked to windows and slide off smoothly.
/// </summary>
public sealed class WindowSurfaceTracker
{
    private readonly uint _ownProcessId = (uint)Environment.ProcessId;
    private readonly Dictionary<nint, (float Left, float Top)> _previousPositions = new();
    private readonly List<nint> _trackedWindowHwnds = new(24);
    private readonly StringBuilder _classNameBuf = new(128);
    private double _lastFullDiscoveryTime = -10.0;

    private static readonly HashSet<string> IgnoredClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "Windows.UI.Core.CoreWindow",
        "EdgeUiInputTopWndClass",
        "DummyDWMListenerWindow",
        "ForegroundStaging",
        "ApplicationManager_DesktopShellWindow",
        "tooltips_class32",
        "Xaml_WindowedPopupClass",
        "Shell_InputSwitchTopLevelWindow",
        "NotifyIconOverflowWindow",
        "TopLevelWindowForOverflowXamlIsland",
        "MSCTFIME UI",
        "IME"
    };

    public List<SurfaceRect> CaptureSurfaces(
        MonitorInfoModel monitor,
        bool includeWindows,
        bool includeTaskbar,
        float deltaSeconds,
        double elapsedSeconds = 0)
    {
        var surfaces = new List<SurfaceRect>(24);
        var currentPositions = new Dictionary<nint, (float Left, float Top)>();
        float invDt = deltaSeconds > 0.002f ? 1f / deltaSeconds : 60f;
        float invScale = monitor.DpiScale > 0.1f ? 1f / monitor.DpiScale : 1f;

        if (includeTaskbar)
        {
            TryAddTaskbar(monitor, invScale, surfaces);
        }

        if (includeWindows)
        {
            // Full Z-order discovery every 150ms; 60Hz fast rect refresh in between for zero-lag window dragging!
            bool doFullDiscovery = elapsedSeconds <= 0 || (elapsedSeconds - _lastFullDiscoveryTime) >= 0.15;
            if (doFullDiscovery)
            {
                _lastFullDiscoveryTime = elapsedSeconds;
                DiscoverVisibleWindows(monitor, invScale, invDt, surfaces, currentPositions);
            }
            else
            {
                RefreshTrackedWindows(monitor, invScale, invDt, surfaces, currentPositions);
            }
        }

        _previousPositions.Clear();
        foreach (var kv in currentPositions)
            _previousPositions[kv.Key] = kv.Value;

        return surfaces;
    }

    private void DiscoverVisibleWindows(
        MonitorInfoModel monitor,
        float invScale,
        float invDt,
        List<SurfaceRect> surfaces,
        Dictionary<nint, (float Left, float Top)> currentPositions)
    {
        _trackedWindowHwnds.Clear();
        var occluders = new List<Win32Native.RECT>(24);
        int rectSize = Marshal.SizeOf<Win32Native.RECT>();

        Win32Native.EnumWindows((hwnd, _) =>
        {
            if (!IsEligibleWindow(hwnd, out var rect, rectSize))
                return true;

            // Check intersection with this monitor
            if (rect.Right <= monitor.BoundsLeft || rect.Left >= monitor.BoundsLeft + monitor.BoundsWidth ||
                rect.Bottom <= monitor.BoundsTop || rect.Top >= monitor.BoundsTop + monitor.BoundsHeight)
                return true;

            bool isAtTopEdge = rect.Top <= monitor.BoundsTop + 4;

            if (!isAtTopEdge)
            {
                float localLeft = (Math.Max(rect.Left, monitor.BoundsLeft) - monitor.BoundsLeft) * invScale;
                float localRight = (Math.Min(rect.Right, monitor.BoundsLeft + monitor.BoundsWidth) - monitor.BoundsLeft) * invScale;
                float localTop = (rect.Top - monitor.BoundsTop) * invScale;
                float localBottom = (Math.Min(rect.Bottom, monitor.BoundsTop + monitor.BoundsHeight) - monitor.BoundsTop) * invScale;

                if (localRight - localLeft > 60f && !IsTopEdgeFullyOccluded(rect, occluders))
                {
                    float vx = 0f, vy = 0f;
                    if (_previousPositions.TryGetValue(hwnd, out var prev))
                    {
                        vx = (localLeft - prev.Left) * invDt;
                        vy = (localTop - prev.Top) * invDt;
                    }
                    currentPositions[hwnd] = (localLeft, localTop);
                    _trackedWindowHwnds.Add(hwnd);

                    surfaces.Add(new SurfaceRect(hwnd, localLeft, localTop, localRight, localBottom, vx, vy, false));
                }
            }

            occluders.Add(rect);
            return surfaces.Count < 24;
        }, nint.Zero);
    }

    private void RefreshTrackedWindows(
        MonitorInfoModel monitor,
        float invScale,
        float invDt,
        List<SurfaceRect> surfaces,
        Dictionary<nint, (float Left, float Top)> currentPositions)
    {
        int rectSize = Marshal.SizeOf<Win32Native.RECT>();
        foreach (var hwnd in _trackedWindowHwnds)
        {
            if (!Win32Native.IsWindowVisible(hwnd) || Win32Native.IsIconic(hwnd))
                continue;

            Win32Native.RECT rect;
            if (Win32Native.DwmGetWindowAttribute(hwnd, Win32Native.DWMWA_EXTENDED_FRAME_BOUNDS, out rect, rectSize) != 0)
            {
                if (!Win32Native.GetWindowRect(hwnd, out rect))
                    continue;
            }

            if (rect.Top <= monitor.BoundsTop + 4)
                continue;

            float localLeft = (Math.Max(rect.Left, monitor.BoundsLeft) - monitor.BoundsLeft) * invScale;
            float localRight = (Math.Min(rect.Right, monitor.BoundsLeft + monitor.BoundsWidth) - monitor.BoundsLeft) * invScale;
            float localTop = (rect.Top - monitor.BoundsTop) * invScale;
            float localBottom = (Math.Min(rect.Bottom, monitor.BoundsTop + monitor.BoundsHeight) - monitor.BoundsTop) * invScale;

            if (localRight - localLeft <= 60f)
                continue;

            float vx = 0f, vy = 0f;
            if (_previousPositions.TryGetValue(hwnd, out var prev))
            {
                vx = (localLeft - prev.Left) * invDt;
                vy = (localTop - prev.Top) * invDt;
            }
            currentPositions[hwnd] = (localLeft, localTop);
            surfaces.Add(new SurfaceRect(hwnd, localLeft, localTop, localRight, localBottom, vx, vy, false));
        }
    }

    private bool IsEligibleWindow(nint hwnd, out Win32Native.RECT rect, int rectSize)
    {
        rect = default;
        if (!Win32Native.IsWindowVisible(hwnd) || Win32Native.IsIconic(hwnd))
            return false;

        Win32Native.GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == _ownProcessId)
            return false;

        // Ignore tool windows, transparent overlays, and non-activating helper popups
        long exStyle = Win32Native.GetWindowLongPtr(hwnd, Win32Native.GWL_EXSTYLE).ToInt64();
        if ((exStyle & Win32Native.WS_EX_TOOLWINDOW) != 0 ||
            (exStyle & Win32Native.WS_EX_TRANSPARENT) != 0 ||
            (exStyle & Win32Native.WS_EX_NOACTIVATE) != 0)
            return false;

        // Ignore cloaked Windows 11 UWP/virtual-desktop windows
        if (Win32Native.DwmGetWindowAttribute(hwnd, Win32Native.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
            return false;

        _classNameBuf.Clear();
        Win32Native.GetClassName(hwnd, _classNameBuf, _classNameBuf.Capacity);
        string cls = _classNameBuf.ToString();
        if (IgnoredClasses.Contains(cls))
            return false;

        if (Win32Native.DwmGetWindowAttribute(hwnd, Win32Native.DWMWA_EXTENDED_FRAME_BOUNDS, out rect, rectSize) != 0)
        {
            if (!Win32Native.GetWindowRect(hwnd, out rect))
                return false;
        }

        return rect.Width >= 140 && rect.Height >= 80;
    }

    private static bool IsTopEdgeFullyOccluded(Win32Native.RECT candidate, List<Win32Native.RECT> occluders)
    {
        if (occluders.Count == 0) return false;
        int topY = candidate.Top + 3;
        int w = candidate.Width;
        int p1 = candidate.Left + w / 4;
        int p2 = candidate.Left + w / 2;
        int p3 = candidate.Left + (w * 3) / 4;

        bool c1 = false, c2 = false, c3 = false;
        foreach (var occ in occluders)
        {
            if (topY >= occ.Top && topY <= occ.Bottom)
            {
                if (!c1 && p1 >= occ.Left && p1 <= occ.Right) c1 = true;
                if (!c2 && p2 >= occ.Left && p2 <= occ.Right) c2 = true;
                if (!c3 && p3 >= occ.Left && p3 <= occ.Right) c3 = true;
                if (c1 && c2 && c3) return true;
            }
        }
        return false;
    }

    private static void TryAddTaskbar(MonitorInfoModel monitor, float invScale, List<SurfaceRect> surfaces)
    {
        if (monitor.IsPrimary)
        {
            nint taskbar = Win32Native.FindWindow("Shell_TrayWnd", null);
            if (taskbar != nint.Zero && Win32Native.GetWindowRect(taskbar, out var r) && r.Width > 50 && r.Height > 10)
            {
                AddIfOnMonitor(taskbar, r, monitor, invScale, surfaces);
                return;
            }
        }
        else
        {
            nint sec = nint.Zero;
            while ((sec = Win32Native.FindWindowEx(nint.Zero, sec, "Shell_SecondaryTrayWnd", null)) != nint.Zero)
            {
                if (Win32Native.GetWindowRect(sec, out var r) &&
                    r.Right > monitor.BoundsLeft && r.Left < monitor.BoundsLeft + monitor.BoundsWidth)
                {
                    AddIfOnMonitor(sec, r, monitor, invScale, surfaces);
                    return;
                }
            }
        }

        float fallbackTop = (monitor.WorkTop + monitor.WorkHeight - monitor.BoundsTop) * invScale;
        float width = monitor.BoundsWidth * invScale;
        float height = monitor.BoundsHeight * invScale;
        if (fallbackTop >= height - 2f)
            fallbackTop = height - 48f;
        surfaces.Add(new SurfaceRect(nint.Zero, 0, fallbackTop, width, height, 0, 0, true));
    }

    private static void AddIfOnMonitor(nint hwnd, Win32Native.RECT r, MonitorInfoModel monitor, float invScale, List<SurfaceRect> surfaces)
    {
        float left = Math.Max(0, (r.Left - monitor.BoundsLeft) * invScale);
        float top = (r.Top - monitor.BoundsTop) * invScale;
        float right = Math.Min(monitor.BoundsWidth * invScale, (r.Right - monitor.BoundsLeft) * invScale);
        float bottom = (r.Bottom - monitor.BoundsTop) * invScale;
        surfaces.Add(new SurfaceRect(hwnd, left, top, right, bottom, 0, 0, true));
    }
}
