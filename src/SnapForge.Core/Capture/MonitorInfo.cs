namespace SnapForge.Core.Capture;

/// <summary>
/// Describes a physical monitor / display.
/// </summary>
/// <param name="Id">Stable platform id (e.g. HMONITOR string on Windows).</param>
/// <param name="Bounds">Bounds in virtual-desktop coordinates.</param>
/// <param name="WorkArea">Work area excluding taskbar / docked panels.</param>
/// <param name="ScaleFactor">DPI scale (1.0 = 100%, 1.5 = 150%, …).</param>
/// <param name="IsPrimary">Whether this monitor is the system primary.</param>
/// <param name="DeviceName">Human-readable device name.</param>
public sealed record MonitorInfo(
    string Id,
    CaptureRegion Bounds,
    CaptureRegion WorkArea,
    double ScaleFactor,
    bool IsPrimary,
    string DeviceName);
