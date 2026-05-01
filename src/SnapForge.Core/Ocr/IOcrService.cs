using SnapForge.Core.Capture;

namespace SnapForge.Core.Ocr;

/// <summary>
/// OCR over a captured image. The Windows implementation uses
/// <c>Windows.Media.Ocr.OcrEngine</c>, which ships with Windows 10+.
/// </summary>
public interface IOcrService
{
    /// <summary>The list of OCR languages currently installed on the host.</summary>
    IReadOnlyList<OcrLanguage> GetAvailableLanguages();

    /// <summary>Run OCR on the captured image.</summary>
    /// <param name="capture">Pixel data to recognize.</param>
    /// <param name="languageTag">
    /// BCP-47 language tag (e.g. <c>en-US</c>, <c>ru-RU</c>). When null, the
    /// service uses the OS UI language fallback chain.
    /// </param>
    Task<OcrResult> RecognizeAsync(
        CaptureResult capture,
        string? languageTag = null,
        CancellationToken cancellationToken = default);
}

public sealed record OcrLanguage(string LanguageTag, string DisplayName);

public sealed record OcrResult(string Text, double Confidence, string LanguageTag, IReadOnlyList<OcrLine> Lines);

public sealed record OcrLine(string Text, CaptureRegion BoundingBox);
