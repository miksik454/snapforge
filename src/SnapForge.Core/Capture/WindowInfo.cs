namespace SnapForge.Core.Capture;

/// <summary>
/// Describes a top-level window discoverable for window-mode capture.
/// </summary>
/// <param name="Handle">Native window handle as a string (HWND on Windows).</param>
/// <param name="Title">Window title; empty string if unavailable.</param>
/// <param name="ProcessName">Owning process executable name (no extension).</param>
/// <param name="Bounds">Bounding rectangle in virtual-desktop coordinates.</param>
public sealed record WindowInfo(
    string Handle,
    string Title,
    string ProcessName,
    CaptureRegion Bounds);
