namespace SnapForge.Core.Capture;

/// <summary>
/// A request to perform a capture, fully resolved (no UI interaction needed).
/// </summary>
/// <param name="Mode">What to capture.</param>
/// <param name="Region">
/// Explicit region. Required when <see cref="Mode"/> is
/// <see cref="CaptureMode.Region"/> or <see cref="CaptureMode.LastRegion"/>.
/// </param>
/// <param name="Window">Target window when <see cref="Mode"/> is <see cref="CaptureMode.Window"/>.</param>
/// <param name="Monitor">Specific monitor for monitor-mode captures.</param>
/// <param name="IncludeCursor">Whether to render the mouse cursor into the capture.</param>
/// <param name="DelayMs">Optional countdown delay in milliseconds before capture.</param>
public sealed record CaptureRequest(
    CaptureMode Mode,
    CaptureRegion? Region = null,
    WindowInfo? Window = null,
    MonitorInfo? Monitor = null,
    bool IncludeCursor = false,
    int DelayMs = 0);
