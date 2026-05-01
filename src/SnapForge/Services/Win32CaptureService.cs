using System.Runtime.InteropServices;
using SnapForge.Core.Capture;
using SnapForge.Interop;
using static SnapForge.Interop.NativeMethods;

namespace SnapForge.Services;

/// <summary>
/// GDI-based screen capture. Uses BitBlt against the desktop DC; supports the
/// full virtual desktop and respects per-monitor DPI. Cursor rendering is
/// optional and uses DrawIconEx so themed cursors come through correctly.
/// </summary>
public sealed class Win32CaptureService : IScreenCaptureService
{
    public IReadOnlyList<MonitorInfo> GetMonitors() => MonitorEnumerator.Enumerate();

    public MonitorInfo? GetMonitorAt(int x, int y) => MonitorEnumerator.GetMonitorAt(x, y);

    public IReadOnlyList<WindowInfo> GetCapturableWindows() => WindowEnumerator.Enumerate();

    public async Task<CaptureResult> CaptureAsync(CaptureRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.DelayMs > 0)
        {
            await Task.Delay(request.DelayMs, cancellationToken).ConfigureAwait(false);
        }

        var region = ResolveRegion(request, out var window);
        if (region.IsEmpty)
        {
            throw new InvalidOperationException("Capture region is empty.");
        }

        var (pixels, stride) = CaptureBitmapBytes(region, request.IncludeCursor);

        return new CaptureResult(
            region: region,
            width: region.Width,
            height: region.Height,
            pixelFormat: CapturePixelFormat.Bgra32,
            pixelData: pixels,
            stride: stride,
            capturedAtUtc: DateTime.UtcNow,
            window: window);
    }

    private CaptureRegion ResolveRegion(CaptureRequest request, out WindowInfo? window)
    {
        window = null;

        switch (request.Mode)
        {
            case CaptureMode.Region:
            case CaptureMode.LastRegion:
                if (request.Region is not { } r || r.IsEmpty)
                {
                    throw new ArgumentException("Region capture requires a non-empty region.", nameof(request));
                }

                return r;

            case CaptureMode.Window:
                if (request.Window is null)
                {
                    throw new ArgumentException("Window capture requires a target window.", nameof(request));
                }

                window = request.Window;
                return request.Window.Bounds;

            case CaptureMode.ActiveMonitor:
                var active = request.Monitor ?? GetMonitorUnderCursor() ?? GetPrimaryMonitor();
                return active.Bounds;

            case CaptureMode.ForegroundMonitor:
                var fg = WindowEnumerator.GetForegroundWindowInfo();
                if (fg is not null)
                {
                    var center = (fg.Bounds.X + fg.Bounds.Width / 2, fg.Bounds.Y + fg.Bounds.Height / 2);
                    var mon = GetMonitorAt(center.Item1, center.Item2) ?? GetPrimaryMonitor();
                    return mon.Bounds;
                }

                return GetPrimaryMonitor().Bounds;

            case CaptureMode.AllMonitors:
                return GetVirtualDesktopBounds();

            default:
                throw new ArgumentOutOfRangeException(nameof(request), request.Mode, "Unsupported capture mode.");
        }
    }

    private MonitorInfo GetPrimaryMonitor()
    {
        var monitors = GetMonitors();
        return monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors.First();
    }

    private MonitorInfo? GetMonitorUnderCursor()
    {
        if (!GetCursorPos(out var pt))
        {
            return null;
        }

        return GetMonitorAt(pt.X, pt.Y);
    }

    private CaptureRegion GetVirtualDesktopBounds()
    {
        var monitors = GetMonitors();
        if (monitors.Count == 0)
        {
            return new CaptureRegion(0, 0, 1920, 1080);
        }

        int left = monitors.Min(m => m.Bounds.X);
        int top = monitors.Min(m => m.Bounds.Y);
        int right = monitors.Max(m => m.Bounds.Right);
        int bottom = monitors.Max(m => m.Bounds.Bottom);
        return new CaptureRegion(left, top, right - left, bottom - top);
    }

    private (byte[] Pixels, int Stride) CaptureBitmapBytes(CaptureRegion region, bool includeCursor)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        if (screenDc == IntPtr.Zero)
        {
            throw new InvalidOperationException("GetDC failed.");
        }

        IntPtr memoryDc = IntPtr.Zero;
        IntPtr bitmap = IntPtr.Zero;
        IntPtr previous = IntPtr.Zero;

        try
        {
            memoryDc = CreateCompatibleDC(screenDc);
            if (memoryDc == IntPtr.Zero)
            {
                throw new InvalidOperationException("CreateCompatibleDC failed.");
            }

            bitmap = CreateCompatibleBitmap(screenDc, region.Width, region.Height);
            if (bitmap == IntPtr.Zero)
            {
                throw new InvalidOperationException("CreateCompatibleBitmap failed.");
            }

            previous = SelectObject(memoryDc, bitmap);

            if (!BitBlt(
                memoryDc, 0, 0, region.Width, region.Height,
                screenDc, region.X, region.Y, SRCCOPY | CAPTUREBLT))
            {
                throw new InvalidOperationException("BitBlt failed.");
            }

            if (includeCursor)
            {
                DrawCursor(memoryDc, region);
            }

            int stride = region.Width * 4;
            byte[] buffer = new byte[stride * region.Height];

            var bmi = new BitmapInfo
            {
                bmiHeader = new BitmapInfoHeader
                {
                    biSize = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                    biWidth = region.Width,
                    // Negative height ⇒ top-down DIB, which matches our docs.
                    biHeight = -region.Height,
                    biPlanes = 1,
                    biBitCount = 32,
                    biCompression = BI_RGB,
                },
                bmiColors = new uint[256],
            };

            int scanLines = GetDIBits(
                memoryDc, bitmap, 0, (uint)region.Height,
                buffer, ref bmi, DIB_RGB_COLORS);
            if (scanLines == 0)
            {
                throw new InvalidOperationException("GetDIBits returned 0.");
            }

            return (buffer, stride);
        }
        finally
        {
            if (previous != IntPtr.Zero)
            {
                SelectObject(memoryDc, previous);
            }

            if (bitmap != IntPtr.Zero)
            {
                DeleteObject(bitmap);
            }

            if (memoryDc != IntPtr.Zero)
            {
                DeleteDC(memoryDc);
            }

            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    private static void DrawCursor(IntPtr dc, CaptureRegion region)
    {
        var ci = new CursorInfo { cbSize = Marshal.SizeOf<CursorInfo>() };
        if (!GetCursorInfo(ref ci) || (ci.flags & CURSOR_SHOWING) == 0 || ci.hCursor == IntPtr.Zero)
        {
            return;
        }

        int x = ci.ptScreenPos.X - region.X;
        int y = ci.ptScreenPos.Y - region.Y;
        DrawIconEx(dc, x, y, ci.hCursor, 0, 0, 0, IntPtr.Zero, DI_NORMAL);
    }
}
