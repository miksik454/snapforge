using System.Windows.Media.Imaging;
using SnapForge.Core.Capture;

namespace SnapForge.Services;

/// <summary>
/// Helper that captures a frozen snapshot of the desktop for the selection
/// overlay. We use the same Win32 capture path so the overlay shows pixel-
/// accurate content under a dim layer.
/// </summary>
internal static class DesktopSnapshot
{
    public static BitmapSource Capture(CaptureRegion virtualBounds)
    {
        var service = new Win32CaptureService();
        var request = new CaptureRequest(CaptureMode.Region, Region: virtualBounds);
        var capture = service.CaptureAsync(request).GetAwaiter().GetResult();
        return WicImageEncoder.ToBitmapSource(capture);
    }
}
