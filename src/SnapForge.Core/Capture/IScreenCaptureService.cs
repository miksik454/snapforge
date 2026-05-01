namespace SnapForge.Core.Capture;

/// <summary>
/// Platform-specific screen capture. The Windows implementation lives in the
/// <c>SnapForge</c> project; tests can substitute a fake.
/// </summary>
public interface IScreenCaptureService
{
    /// <summary>Enumerates all currently connected monitors.</summary>
    IReadOnlyList<MonitorInfo> GetMonitors();

    /// <summary>Returns the monitor that contains the given virtual-desktop point, or null.</summary>
    MonitorInfo? GetMonitorAt(int x, int y);

    /// <summary>Enumerates capturable top-level windows in z-order (frontmost first).</summary>
    IReadOnlyList<WindowInfo> GetCapturableWindows();

    /// <summary>Performs the capture described by <paramref name="request"/>.</summary>
    Task<CaptureResult> CaptureAsync(CaptureRequest request, CancellationToken cancellationToken = default);
}
