namespace SnapForge.Core.Capture;

/// <summary>
/// The pixel data and metadata produced by a successful capture.
/// </summary>
public sealed class CaptureResult : IDisposable
{
    /// <summary>The actual region captured (after clamping / window resolution).</summary>
    public CaptureRegion Region { get; }

    /// <summary>Width of <see cref="PixelData"/> in pixels.</summary>
    public int Width { get; }

    /// <summary>Height of <see cref="PixelData"/> in pixels.</summary>
    public int Height { get; }

    /// <summary>Pixel format of the buffer.</summary>
    public CapturePixelFormat PixelFormat { get; }

    /// <summary>
    /// Raw pixel data, top-down, packed (no row padding) unless
    /// <see cref="Stride"/> says otherwise.
    /// </summary>
    public byte[] PixelData { get; }

    /// <summary>Bytes per scanline. May be larger than <c>Width * BytesPerPixel</c> for aligned buffers.</summary>
    public int Stride { get; }

    /// <summary>UTC timestamp when the capture was taken.</summary>
    public DateTime CapturedAtUtc { get; }

    /// <summary>The window that was captured, if any.</summary>
    public WindowInfo? Window { get; }

    public CaptureResult(
        CaptureRegion region,
        int width,
        int height,
        CapturePixelFormat pixelFormat,
        byte[] pixelData,
        int stride,
        DateTime capturedAtUtc,
        WindowInfo? window = null)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        if (pixelData is null)
        {
            throw new ArgumentNullException(nameof(pixelData));
        }

        Region = region;
        Width = width;
        Height = height;
        PixelFormat = pixelFormat;
        PixelData = pixelData;
        Stride = stride;
        CapturedAtUtc = capturedAtUtc;
        Window = window;
    }

    public void Dispose()
    {
        // PixelData is a managed byte[] so nothing to release explicitly today.
        // Keeping IDisposable for forward-compat (if we move to native buffers).
    }
}

public enum CapturePixelFormat
{
    /// <summary>32-bit BGRA, premultiplied alpha disabled, top-down.</summary>
    Bgra32,
}
