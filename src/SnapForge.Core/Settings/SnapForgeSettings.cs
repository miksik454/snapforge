using SnapForge.Core.Capture;
using SnapForge.Core.Imaging;

namespace SnapForge.Core.Settings;

/// <summary>
/// User-facing configuration for SnapForge. Persisted as JSON.
/// </summary>
public sealed class SnapForgeSettings
{
    /// <summary>Settings schema version, bumped when an incompatible field is added.</summary>
    public int SchemaVersion { get; set; } = 1;

    /// <summary>Folder where saved screenshots are written. <c>null</c> means use the default Pictures\SnapForge folder.</summary>
    public string? OutputDirectory { get; set; }

    /// <summary>Filename template (see <see cref="FileNaming.FileNameTemplate"/>).</summary>
    public string FileNameTemplate { get; set; } = "{date}_{time}_{counter:0000}";

    /// <summary>Default image format used when saving and copying to clipboard.</summary>
    public ImageFormat ImageFormat { get; set; } = ImageFormat.Png;

    /// <summary>JPEG quality (1–100), used when <see cref="ImageFormat"/> is JPEG.</summary>
    public int JpegQuality { get; set; } = 92;

    /// <summary>WebP quality (1–100), used when <see cref="ImageFormat"/> is WebP.</summary>
    public int WebPQuality { get; set; } = 92;

    /// <summary>Whether the mouse cursor is rendered into the captured image.</summary>
    public bool IncludeCursor { get; set; }

    /// <summary>Whether to start SnapForge automatically when the user logs in.</summary>
    public bool LaunchOnStartup { get; set; }

    /// <summary>OCR language tag (e.g. <c>ru-RU</c>); null = OS default.</summary>
    public string? OcrLanguageTag { get; set; }

    /// <summary>Pipeline of actions to run after a successful capture, in order.</summary>
    public List<PostCaptureAction> PostCapturePipeline { get; set; } = new()
    {
        PostCaptureAction.SaveToDisk,
        PostCaptureAction.CopyImageToClipboard,
        PostCaptureAction.ShowNotification,
    };

    /// <summary>Configured global hotkey bindings.</summary>
    public List<HotkeyBinding> Hotkeys { get; set; } = new()
    {
        // Win+Shift+S replacement for region capture: Ctrl+PrintScreen
        new HotkeyBinding(CaptureMode.Region, HotkeyModifiers.Control, VirtualKeySnapshot, "Ctrl+PrintScreen"),
        new HotkeyBinding(CaptureMode.Window, HotkeyModifiers.Alt, VirtualKeySnapshot, "Alt+PrintScreen"),
        new HotkeyBinding(CaptureMode.AllMonitors, HotkeyModifiers.None, VirtualKeySnapshot, "PrintScreen"),
        new HotkeyBinding(CaptureMode.LastRegion, HotkeyModifiers.Control | HotkeyModifiers.Shift, VirtualKeySnapshot, "Ctrl+Shift+PrintScreen"),
    };

    /// <summary>Counter persisted across sessions, used by <c>{counter}</c> in the file name template.</summary>
    public int FileCounter { get; set; } = 1;

    /// <summary>Last region the user selected, replayed by <see cref="CaptureMode.LastRegion"/>.</summary>
    public CaptureRegion? LastRegion { get; set; }

    /// <summary>VK_SNAPSHOT (PrintScreen) — kept here as a constant so we can reference it without WinAPI.</summary>
    private const uint VirtualKeySnapshot = 0x2C;

    public SnapForgeSettings Clone()
    {
        return new SnapForgeSettings
        {
            SchemaVersion = SchemaVersion,
            OutputDirectory = OutputDirectory,
            FileNameTemplate = FileNameTemplate,
            ImageFormat = ImageFormat,
            JpegQuality = JpegQuality,
            WebPQuality = WebPQuality,
            IncludeCursor = IncludeCursor,
            LaunchOnStartup = LaunchOnStartup,
            OcrLanguageTag = OcrLanguageTag,
            PostCapturePipeline = new List<PostCaptureAction>(PostCapturePipeline),
            Hotkeys = Hotkeys.Select(h => h with { }).ToList(),
            FileCounter = FileCounter,
            LastRegion = LastRegion,
        };
    }
}
