using System.Diagnostics;
using System.Text;
using SnapForge.Core.Capture;
using static SnapForge.Interop.NativeMethods;

namespace SnapForge.Interop;

/// <summary>
/// Discovers top-level capturable windows for window-mode screenshots.
/// </summary>
internal static class WindowEnumerator
{
    public static IReadOnlyList<WindowInfo> Enumerate()
    {
        var results = new List<WindowInfo>();

        EnumWindows((hWnd, _) =>
        {
            try
            {
                if (!IsWindowVisible(hWnd))
                {
                    return true;
                }

                // Skip cloaked windows (e.g. UWP shell windows that aren't really shown).
                int cloaked = 0;
                _ = DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out var dummy, sizeof(int));
                if (cloaked != 0)
                {
                    return true;
                }

                int titleLength = GetWindowTextLength(hWnd);
                if (titleLength <= 0)
                {
                    return true;
                }

                var sb = new StringBuilder(titleLength + 1);
                GetWindowText(hWnd, sb, sb.Capacity);
                string title = sb.ToString();

                // Use DWM extended frame bounds for the visible rectangle (drops the
                // invisible resize border that GetWindowRect includes).
                Rect rect;
                if (DwmGetWindowAttribute(
                        hWnd,
                        DWMWA_EXTENDED_FRAME_BOUNDS,
                        out rect,
                        System.Runtime.InteropServices.Marshal.SizeOf<Rect>()) != 0
                    || rect.Width <= 0
                    || rect.Height <= 0)
                {
                    if (!GetWindowRect(hWnd, out rect))
                    {
                        return true;
                    }
                }

                if (rect.Width <= 1 || rect.Height <= 1)
                {
                    return true;
                }

                string processName = TryGetProcessName(hWnd);

                results.Add(new WindowInfo(
                    Handle: hWnd.ToInt64().ToString("X"),
                    Title: title,
                    ProcessName: processName,
                    Bounds: new CaptureRegion(rect.Left, rect.Top, rect.Width, rect.Height)));
            }
            catch
            {
                // Defensive: never let enumeration fail because of a single weird window.
            }

            return true;
        }, IntPtr.Zero);

        return results;
    }

    public static WindowInfo? GetForegroundWindowInfo()
    {
        IntPtr h = GetForegroundWindow();
        return h == IntPtr.Zero ? null : Describe(h);
    }

    public static WindowInfo? GetWindowAt(int x, int y)
    {
        var pt = new Point { X = x, Y = y };
        IntPtr h = WindowFromPoint(pt);
        if (h == IntPtr.Zero)
        {
            return null;
        }

        IntPtr root = GetAncestor(h, GA_ROOT);
        return Describe(root == IntPtr.Zero ? h : root);
    }

    private static WindowInfo? Describe(IntPtr hWnd)
    {
        if (!GetWindowRect(hWnd, out var rect))
        {
            return null;
        }

        var sb = new StringBuilder(GetWindowTextLength(hWnd) + 1);
        GetWindowText(hWnd, sb, sb.Capacity);

        return new WindowInfo(
            Handle: hWnd.ToInt64().ToString("X"),
            Title: sb.ToString(),
            ProcessName: TryGetProcessName(hWnd),
            Bounds: new CaptureRegion(rect.Left, rect.Top, rect.Width, rect.Height));
    }

    private static string TryGetProcessName(IntPtr hWnd)
    {
        try
        {
            GetWindowThreadProcessId(hWnd, out uint pid);
            using var p = Process.GetProcessById((int)pid);
            return p.ProcessName ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }
}
