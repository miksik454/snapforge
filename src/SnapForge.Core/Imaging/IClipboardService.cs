using SnapForge.Core.Capture;

namespace SnapForge.Core.Imaging;

/// <summary>
/// Abstraction over the OS clipboard, scoped to the operations SnapForge needs.
/// </summary>
public interface IClipboardService
{
    /// <summary>Copy a captured image to the clipboard as a bitmap.</summary>
    Task SetImageAsync(CaptureResult capture, CancellationToken cancellationToken = default);

    /// <summary>Copy plain text to the clipboard (used by the OCR action).</summary>
    Task SetTextAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>Copy a file path reference to the clipboard (CF_HDROP-style).</summary>
    Task SetFileAsync(string filePath, CancellationToken cancellationToken = default);
}
