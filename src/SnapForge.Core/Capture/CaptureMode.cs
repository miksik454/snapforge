namespace SnapForge.Core.Capture;

/// <summary>
/// Specifies what part of the screen the user wants to capture.
/// </summary>
public enum CaptureMode
{
    /// <summary>User drags a rectangular region with the mouse.</summary>
    Region,

    /// <summary>User clicks a top-level window; its bounding rectangle is captured.</summary>
    Window,

    /// <summary>The monitor that currently contains the mouse cursor.</summary>
    ActiveMonitor,

    /// <summary>The monitor that contains the active foreground window.</summary>
    ForegroundMonitor,

    /// <summary>The full virtual desktop spanning all monitors.</summary>
    AllMonitors,

    /// <summary>The last captured region, replayed.</summary>
    LastRegion,
}
