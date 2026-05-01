using SnapForge.Core.Capture;

namespace SnapForge.Core.PostCapture;

/// <summary>
/// Opens an interactive annotation editor for a captured image. The editor
/// returns the (possibly edited) capture, or <c>null</c> if the user cancelled.
/// </summary>
public interface IAnnotationEditor
{
    Task<CaptureResult?> EditAsync(CaptureResult capture, CancellationToken cancellationToken = default);
}
