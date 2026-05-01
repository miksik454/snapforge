using System.Runtime.InteropServices.WindowsRuntime;
using SnapForge.Core.Capture;
using SnapForge.Core.Ocr;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using CoreOcrLine = SnapForge.Core.Ocr.OcrLine;
using CoreOcrResult = SnapForge.Core.Ocr.OcrResult;
using WinOcrLine = Windows.Media.Ocr.OcrLine;

namespace SnapForge.Services;

/// <summary>
/// OCR via <c>Windows.Media.Ocr.OcrEngine</c>, which ships with Windows 10+.
/// </summary>
public sealed class WindowsOcrService : IOcrService
{
    public IReadOnlyList<OcrLanguage> GetAvailableLanguages()
    {
        var languages = OcrEngine.AvailableRecognizerLanguages;
        if (languages is null || languages.Count == 0)
        {
            return Array.Empty<OcrLanguage>();
        }

        return languages
            .Select(l => new OcrLanguage(l.LanguageTag, l.DisplayName))
            .ToArray();
    }

    public async Task<CoreOcrResult> RecognizeAsync(
        CaptureResult capture,
        string? languageTag = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);

        var engine = ResolveEngine(languageTag);
        if (engine is null)
        {
            return new CoreOcrResult(string.Empty, 0, languageTag ?? string.Empty, Array.Empty<CoreOcrLine>());
        }

        var bitmap = CreateSoftwareBitmap(capture, cancellationToken);
        var winResult = await engine.RecognizeAsync(bitmap).AsTask(cancellationToken).ConfigureAwait(false);

        var lines = winResult.Lines
            .Select(l => new CoreOcrLine(l.Text, BoundingBoxOf(l)))
            .ToArray();

        // Windows OCR doesn't expose a unified confidence score, so we
        // fall back to 1.0 when we got at least one line to indicate "we
        // got something" rather than an error.
        double confidence = lines.Length == 0 ? 0.0 : 1.0;

        return new CoreOcrResult(
            Text: winResult.Text ?? string.Empty,
            Confidence: confidence,
            LanguageTag: engine.RecognizerLanguage.LanguageTag,
            Lines: lines);
    }

    private static OcrEngine? ResolveEngine(string? languageTag)
    {
        if (!string.IsNullOrWhiteSpace(languageTag))
        {
            try
            {
                var lang = new Language(languageTag);
                if (OcrEngine.IsLanguageSupported(lang))
                {
                    return OcrEngine.TryCreateFromLanguage(lang);
                }
            }
            catch (ArgumentException)
            {
                // Invalid tag — fall through to UI fallback.
            }
        }

        return OcrEngine.TryCreateFromUserProfileLanguages();
    }

    private static SoftwareBitmap CreateSoftwareBitmap(
        CaptureResult capture,
        CancellationToken cancellationToken)
    {
        if (capture.PixelFormat != CapturePixelFormat.Bgra32)
        {
            throw new NotSupportedException("OCR currently expects Bgra32 captures.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var buffer = capture.PixelData.AsBuffer();
        return SoftwareBitmap.CreateCopyFromBuffer(
            buffer,
            BitmapPixelFormat.Bgra8,
            capture.Width,
            capture.Height,
            BitmapAlphaMode.Premultiplied);
    }

    private static CaptureRegion BoundingBoxOf(WinOcrLine line)
    {
        if (line.Words is null || line.Words.Count == 0)
        {
            return new CaptureRegion(0, 0, 0, 0);
        }

        double left = line.Words.Min(w => w.BoundingRect.X);
        double top = line.Words.Min(w => w.BoundingRect.Y);
        double right = line.Words.Max(w => w.BoundingRect.X + w.BoundingRect.Width);
        double bottom = line.Words.Max(w => w.BoundingRect.Y + w.BoundingRect.Height);
        return new CaptureRegion(
            (int)Math.Round(left),
            (int)Math.Round(top),
            (int)Math.Round(right - left),
            (int)Math.Round(bottom - top));
    }
}
