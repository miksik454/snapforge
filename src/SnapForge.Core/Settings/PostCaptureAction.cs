namespace SnapForge.Core.Settings;

/// <summary>
/// One of the actions the user can configure to run after a screenshot is taken.
/// Order in <see cref="SnapForgeSettings.PostCapturePipeline"/> defines execution order.
/// </summary>
public enum PostCaptureAction
{
    /// <summary>Save the image as a file using the configured template.</summary>
    SaveToDisk,

    /// <summary>Copy the image to the clipboard.</summary>
    CopyImageToClipboard,

    /// <summary>Copy the saved file path to the clipboard.</summary>
    CopyFilePathToClipboard,

    /// <summary>Open the annotation editor before any other actions run.</summary>
    OpenInEditor,

    /// <summary>Run OCR and copy the recognized text to the clipboard.</summary>
    RunOcrToClipboard,

    /// <summary>Show a toast / tray balloon confirming the capture.</summary>
    ShowNotification,

    /// <summary>Play the camera-shutter sound.</summary>
    PlayShutterSound,
}
