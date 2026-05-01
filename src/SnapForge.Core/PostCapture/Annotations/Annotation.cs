namespace SnapForge.Core.PostCapture.Annotations;

/// <summary>
/// Annotation primitives the editor supports. The editor is responsible for
/// rendering these on top of the captured bitmap.
/// </summary>
public abstract record Annotation(AnnotationKind Kind);

public enum AnnotationKind
{
    Rectangle,
    Ellipse,
    Arrow,
    Line,
    FreehandPen,
    Highlighter,
    Text,
    Counter,
    Blur,
    Pixelate,
    Crop,
}

public sealed record RectangleAnnotation(
    double X, double Y, double Width, double Height,
    AnnotationStroke Stroke,
    AnnotationFill? Fill = null) : Annotation(AnnotationKind.Rectangle);

public sealed record EllipseAnnotation(
    double X, double Y, double Width, double Height,
    AnnotationStroke Stroke,
    AnnotationFill? Fill = null) : Annotation(AnnotationKind.Ellipse);

public sealed record ArrowAnnotation(
    double X1, double Y1, double X2, double Y2,
    AnnotationStroke Stroke,
    double HeadSize = 12) : Annotation(AnnotationKind.Arrow);

public sealed record LineAnnotation(
    double X1, double Y1, double X2, double Y2,
    AnnotationStroke Stroke) : Annotation(AnnotationKind.Line);

public sealed record FreehandPenAnnotation(
    IReadOnlyList<AnnotationPoint> Points,
    AnnotationStroke Stroke) : Annotation(AnnotationKind.FreehandPen);

public sealed record HighlighterAnnotation(
    IReadOnlyList<AnnotationPoint> Points,
    AnnotationStroke Stroke,
    double Opacity = 0.4) : Annotation(AnnotationKind.Highlighter);

public sealed record TextAnnotation(
    double X, double Y,
    string Text,
    string FontFamily,
    double FontSize,
    AnnotationColor Color,
    bool Bold = false,
    bool Italic = false) : Annotation(AnnotationKind.Text);

public sealed record CounterAnnotation(
    double CenterX, double CenterY,
    int Number,
    double Radius,
    AnnotationStroke Stroke,
    AnnotationFill Fill) : Annotation(AnnotationKind.Counter);

public sealed record BlurAnnotation(
    double X, double Y, double Width, double Height,
    double Radius = 8) : Annotation(AnnotationKind.Blur);

public sealed record PixelateAnnotation(
    double X, double Y, double Width, double Height,
    int BlockSize = 8) : Annotation(AnnotationKind.Pixelate);

public sealed record CropAnnotation(
    double X, double Y, double Width, double Height) : Annotation(AnnotationKind.Crop);

public readonly record struct AnnotationPoint(double X, double Y);

public readonly record struct AnnotationColor(byte R, byte G, byte B, byte A = 255);

public readonly record struct AnnotationStroke(AnnotationColor Color, double Thickness, bool DashedLine = false);

public readonly record struct AnnotationFill(AnnotationColor Color);
