using Microsoft.Extensions.Logging;
using SnapForge.Core.Capture;
using SnapForge.Core.FileNaming;
using SnapForge.Core.Imaging;
using SnapForge.Core.Ocr;
using SnapForge.Core.Settings;

namespace SnapForge.Core.PostCapture;

/// <summary>
/// Result of running the configured post-capture pipeline.
/// </summary>
public sealed record PostCaptureOutcome(
    bool Cancelled,
    string? SavedFilePath,
    bool ImageCopied,
    string? OcrText,
    IReadOnlyList<string> Errors);

/// <summary>
/// Orchestrates the configured chain of <see cref="PostCaptureAction"/>s
/// (save → copy → OCR → notify, etc.). All UI-side dependencies are injected
/// behind interfaces so this class is fully unit-testable.
/// </summary>
public sealed class PostCapturePipeline
{
    private readonly ISettingsStore _settingsStore;
    private readonly IImageEncoder _encoder;
    private readonly IClipboardService _clipboard;
    private readonly IOcrService _ocr;
    private readonly INotificationService _notifications;
    private readonly IAnnotationEditor _editor;
    private readonly IFileSystem _fileSystem;
    private readonly IDefaultDirectoryProvider _directoryProvider;
    private readonly ILogger<PostCapturePipeline> _logger;

    public PostCapturePipeline(
        ISettingsStore settingsStore,
        IImageEncoder encoder,
        IClipboardService clipboard,
        IOcrService ocr,
        INotificationService notifications,
        IAnnotationEditor editor,
        IFileSystem fileSystem,
        IDefaultDirectoryProvider directoryProvider,
        ILogger<PostCapturePipeline> logger)
    {
        _settingsStore = settingsStore;
        _encoder = encoder;
        _clipboard = clipboard;
        _ocr = ocr;
        _notifications = notifications;
        _editor = editor;
        _fileSystem = fileSystem;
        _directoryProvider = directoryProvider;
        _logger = logger;
    }

    public async Task<PostCaptureOutcome> RunAsync(
        CaptureResult capture,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);

        var settings = await _settingsStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        var errors = new List<string>();
        string? savedPath = null;
        string? ocrText = null;
        bool imageCopied = false;
        var workingCapture = capture;

        // The editor always runs first (when configured) because every later
        // action operates on the (possibly edited) image.
        if (settings.PostCapturePipeline.Contains(PostCaptureAction.OpenInEditor))
        {
            try
            {
                var edited = await _editor.EditAsync(workingCapture, cancellationToken).ConfigureAwait(false);
                if (edited is null)
                {
                    _logger.LogInformation("Capture cancelled by user in editor.");
                    return new PostCaptureOutcome(Cancelled: true, null, false, null, Array.Empty<string>());
                }

                workingCapture = edited;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Annotation editor failed.");
                errors.Add($"Editor: {ex.Message}");
            }
        }

        foreach (var action in settings.PostCapturePipeline)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                switch (action)
                {
                    case PostCaptureAction.OpenInEditor:
                        // Already handled above.
                        break;

                    case PostCaptureAction.SaveToDisk:
                        savedPath = await SaveAsync(workingCapture, settings, cancellationToken).ConfigureAwait(false);
                        break;

                    case PostCaptureAction.CopyImageToClipboard:
                        await _clipboard.SetImageAsync(workingCapture, cancellationToken).ConfigureAwait(false);
                        imageCopied = true;
                        break;

                    case PostCaptureAction.CopyFilePathToClipboard:
                        if (savedPath is not null)
                        {
                            await _clipboard.SetFileAsync(savedPath, cancellationToken).ConfigureAwait(false);
                        }
                        break;

                    case PostCaptureAction.RunOcrToClipboard:
                        var ocrResult = await _ocr
                            .RecognizeAsync(workingCapture, settings.OcrLanguageTag, cancellationToken)
                            .ConfigureAwait(false);
                        ocrText = ocrResult.Text;
                        if (!string.IsNullOrEmpty(ocrText))
                        {
                            await _clipboard.SetTextAsync(ocrText, cancellationToken).ConfigureAwait(false);
                            await _notifications.ShowOcrCopiedAsync(ocrText.Length, cancellationToken).ConfigureAwait(false);
                        }
                        break;

                    case PostCaptureAction.ShowNotification:
                        if (savedPath is not null)
                        {
                            await _notifications.ShowCaptureSavedAsync(savedPath, cancellationToken).ConfigureAwait(false);
                        }
                        else if (imageCopied)
                        {
                            await _notifications.ShowCaptureCopiedAsync(cancellationToken).ConfigureAwait(false);
                        }
                        break;

                    case PostCaptureAction.PlayShutterSound:
                        await _notifications.PlayShutterSoundAsync(cancellationToken).ConfigureAwait(false);
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Post-capture action {Action} failed.", action);
                errors.Add($"{action}: {ex.Message}");
            }
        }

        return new PostCaptureOutcome(false, savedPath, imageCopied, ocrText, errors);
    }

    private async Task<string> SaveAsync(
        CaptureResult capture,
        SnapForgeSettings settings,
        CancellationToken cancellationToken)
    {
        string directory = settings.OutputDirectory ?? _directoryProvider.GetDefaultOutputDirectory();
        _fileSystem.CreateDirectory(directory);

        var template = new FileNameTemplate(settings.FileNameTemplate);
        var context = FileNameContext.FromCapture(capture, settings.FileCounter);
        string baseName = template.Render(context);
        string extension = ExtensionFor(settings.ImageFormat);
        string desiredPath = Path.Combine(directory, baseName + extension);
        string finalPath = UniquePathResolver.Resolve(desiredPath, _fileSystem.FileExists);

        var options = new ImageEncoderOptions(
            JpegQuality: settings.JpegQuality,
            WebPQuality: settings.WebPQuality);

        await using (var stream = _fileSystem.CreateFile(finalPath))
        {
            await _encoder
                .EncodeAsync(capture, stream, settings.ImageFormat, options, cancellationToken)
                .ConfigureAwait(false);
        }

        // Persist the bumped counter and last-region before returning.
        settings.FileCounter = unchecked(settings.FileCounter + 1);
        settings.LastRegion = capture.Region;
        await _settingsStore.SaveAsync(settings, cancellationToken).ConfigureAwait(false);

        return finalPath;
    }

    private static string ExtensionFor(ImageFormat format) => format switch
    {
        ImageFormat.Png => ".png",
        ImageFormat.Jpeg => ".jpg",
        ImageFormat.WebP => ".webp",
        ImageFormat.Bmp => ".bmp",
        _ => ".png",
    };
}
