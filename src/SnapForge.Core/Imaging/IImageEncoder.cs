using SnapForge.Core.Capture;

namespace SnapForge.Core.Imaging;

/// <summary>
/// Encodes a raw <see cref="CaptureResult"/> into a platform-friendly image format.
/// </summary>
public interface IImageEncoder
{
    /// <summary>
    /// Encodes <paramref name="capture"/> using <paramref name="format"/> and writes
    /// the bytes to <paramref name="destination"/>.
    /// </summary>
    Task EncodeAsync(
        CaptureResult capture,
        Stream destination,
        ImageFormat format,
        ImageEncoderOptions? options = null,
        CancellationToken cancellationToken = default);
}

public enum ImageFormat
{
    Png,
    Jpeg,
    WebP,
    Bmp,
}

public sealed record ImageEncoderOptions(
    int? JpegQuality = null,
    int? WebPQuality = null,
    bool PngInterlaced = false);
