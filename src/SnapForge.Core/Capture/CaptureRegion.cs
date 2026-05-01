namespace SnapForge.Core.Capture;

/// <summary>
/// A rectangular region on the virtual desktop, in physical pixels.
/// </summary>
/// <param name="X">Left edge in virtual-desktop coordinates.</param>
/// <param name="Y">Top edge in virtual-desktop coordinates.</param>
/// <param name="Width">Width in pixels. Must be positive.</param>
/// <param name="Height">Height in pixels. Must be positive.</param>
public readonly record struct CaptureRegion(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;

    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>
    /// Builds a region from two corner points (in any order). The returned
    /// region is normalized so width/height are always non-negative.
    /// </summary>
    public static CaptureRegion FromPoints(int x1, int y1, int x2, int y2)
    {
        int x = Math.Min(x1, x2);
        int y = Math.Min(y1, y2);
        int w = Math.Abs(x2 - x1);
        int h = Math.Abs(y2 - y1);
        return new CaptureRegion(x, y, w, h);
    }

    /// <summary>
    /// Returns a new region clamped to the given bounds. If the region falls
    /// entirely outside the bounds, the result has zero area.
    /// </summary>
    public CaptureRegion ClampTo(CaptureRegion bounds)
    {
        int x = Math.Max(X, bounds.X);
        int y = Math.Max(Y, bounds.Y);
        int right = Math.Min(Right, bounds.Right);
        int bottom = Math.Min(Bottom, bounds.Bottom);
        int w = Math.Max(0, right - x);
        int h = Math.Max(0, bottom - y);
        return new CaptureRegion(x, y, w, h);
    }

    /// <summary>
    /// Returns a region expanded outward by <paramref name="amount"/> pixels in each direction.
    /// </summary>
    public CaptureRegion Inflate(int amount)
    {
        return new CaptureRegion(X - amount, Y - amount, Width + 2 * amount, Height + 2 * amount);
    }

    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;
}
