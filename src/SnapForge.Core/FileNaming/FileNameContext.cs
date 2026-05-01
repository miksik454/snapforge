using SnapForge.Core.Capture;

namespace SnapForge.Core.FileNaming;

/// <summary>
/// Inputs needed to render a <see cref="FileNameTemplate"/>.
/// </summary>
public sealed record FileNameContext(
    DateTime TimestampLocal,
    int Counter,
    CaptureMode Mode,
    int Width,
    int Height,
    string? WindowTitle = null,
    string? ProcessName = null,
    string? UserName = null,
    string? MachineName = null)
{
    public static FileNameContext FromCapture(CaptureResult capture, int counter)
    {
        ArgumentNullException.ThrowIfNull(capture);
        return new FileNameContext(
            TimestampLocal: capture.CapturedAtUtc.ToLocalTime(),
            Counter: counter,
            Mode: ResolveMode(capture),
            Width: capture.Width,
            Height: capture.Height,
            WindowTitle: capture.Window?.Title,
            ProcessName: capture.Window?.ProcessName,
            UserName: Environment.UserName,
            MachineName: Environment.MachineName);
    }

    private static CaptureMode ResolveMode(CaptureResult capture)
    {
        return capture.Window is not null ? CaptureMode.Window : CaptureMode.Region;
    }
}
