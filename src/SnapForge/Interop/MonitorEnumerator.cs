using SnapForge.Core.Capture;
using static SnapForge.Interop.NativeMethods;

namespace SnapForge.Interop;

/// <summary>
/// Enumerates physical displays and converts them into <see cref="MonitorInfo"/>.
/// </summary>
internal static class MonitorEnumerator
{
    public static IReadOnlyList<MonitorInfo> Enumerate()
    {
        var list = new List<MonitorInfo>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, MonitorCallback, IntPtr.Zero);
        return list;

        bool MonitorCallback(IntPtr hMonitor, IntPtr _, ref Rect __, IntPtr ___)
        {
            if (TryGetMonitor(hMonitor, out var info))
            {
                list.Add(info);
            }

            return true;
        }
    }

    public static MonitorInfo? GetMonitorAt(int x, int y)
    {
        var pt = new Point { X = x, Y = y };
        IntPtr h = MonitorFromPoint(pt, MONITOR_DEFAULTTONULL);
        if (h == IntPtr.Zero)
        {
            return null;
        }

        return TryGetMonitor(h, out var info) ? info : null;
    }

    private static bool TryGetMonitor(IntPtr handle, out MonitorInfo info)
    {
        var mi = new MonitorInfoEx
        {
            cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MonitorInfoEx>(),
        };

        if (!GetMonitorInfo(handle, ref mi))
        {
            info = default!;
            return false;
        }

        double scale = 1.0;
        if (GetDpiForMonitor(handle, MonitorDpiType.EffectiveDpi, out uint dpiX, out _) == 0)
        {
            scale = dpiX / 96.0;
        }

        var bounds = new CaptureRegion(mi.rcMonitor.Left, mi.rcMonitor.Top, mi.rcMonitor.Width, mi.rcMonitor.Height);
        var work = new CaptureRegion(mi.rcWork.Left, mi.rcWork.Top, mi.rcWork.Width, mi.rcWork.Height);

        info = new MonitorInfo(
            Id: handle.ToInt64().ToString("X"),
            Bounds: bounds,
            WorkArea: work,
            ScaleFactor: scale,
            IsPrimary: (mi.dwFlags & MonitorInfoEx.MONITORINFOF_PRIMARY) != 0,
            DeviceName: mi.szDevice ?? string.Empty);
        return true;
    }
}
