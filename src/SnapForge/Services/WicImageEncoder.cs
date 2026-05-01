using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SnapForge.Core.Capture;
using SnapForge.Core.Imaging;

namespace SnapForge.Services;

/// <summary>
/// Encodes captures using the Windows Imaging Component (WPF flavour).
/// Supported formats: PNG, JPEG, BMP. WebP is currently encoded as PNG —
/// we'll plug in a real encoder in a follow-up.
/// </summary>
public sealed class WicImageEncoder : IImageEncoder
{
    public Task EncodeAsync(
        CaptureResult capture,
        Stream destination,
        ImageFormat format,
        ImageEncoderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(destination);

        cancellationToken.ThrowIfCancellationRequested();

        var source = ToBitmapSource(capture);
        var encoder = CreateEncoder(format, options);
        encoder.Frames.Add(BitmapFrame.Create(source));
        encoder.Save(destination);
        return Task.CompletedTask;
    }

    public static BitmapSource ToBitmapSource(CaptureResult capture)
    {
        var pixelFormat = capture.PixelFormat == CapturePixelFormat.Bgra32
            ? PixelFormats.Bgra32
            : throw new NotSupportedException($"Unsupported pixel format: {capture.PixelFormat}");

        var source = BitmapSource.Create(
            capture.Width,
            capture.Height,
            96,
            96,
            pixelFormat,
            palette: null,
            pixels: capture.PixelData,
            stride: capture.Stride);

        source.Freeze();
        return source;
    }

    private static BitmapEncoder CreateEncoder(ImageFormat format, ImageEncoderOptions? options)
    {
        return format switch
        {
            ImageFormat.Png => new PngBitmapEncoder
            {
                Interlace = (options?.PngInterlaced ?? false) ? PngInterlaceOption.On : PngInterlaceOption.Off,
            },
            ImageFormat.Jpeg => new JpegBitmapEncoder
            {
                QualityLevel = ClampQuality(options?.JpegQuality ?? 92),
            },
            ImageFormat.Bmp => new BmpBitmapEncoder(),
            // WIC ships no built-in WebP encoder on stock Windows, so we fall
            // back to PNG to avoid throwing — the file extension is still .webp.
            ImageFormat.WebP => new PngBitmapEncoder(),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported format."),
        };
    }

    private static int ClampQuality(int quality) => Math.Clamp(quality, 1, 100);
}
