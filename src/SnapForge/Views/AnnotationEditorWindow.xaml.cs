using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using SnapForge.Core.Capture;
using SnapForge.Core.PostCapture.Annotations;
using SnapForge.Services;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;

namespace SnapForge.Views;

/// <summary>
/// Bitmap annotation editor: rectangles, ellipses, arrows, lines, freehand,
/// highlighter, text, numbered counters, blur, and crop.
/// </summary>
/// <remarks>
/// The implementation deliberately keeps WPF <see cref="Shape"/> instances on
/// the canvas (instead of immediate-mode drawing) so that undo/redo can simply
/// add and remove visual elements. The final flatten step renders everything
/// to a <see cref="RenderTargetBitmap"/> when the user clicks "Done".
/// </remarks>
public partial class AnnotationEditorWindow : Window
{
    private readonly CaptureResult _original;
    private readonly AnnotationDocument _document = new();
    private readonly CounterAllocator _counterAllocator = new();
    private readonly Stack<UIElement> _undo = new();
    private readonly Stack<UIElement> _redo = new();

    private EditorTool _activeTool = EditorTool.Rectangle;
    private Color _color = Color.FromRgb(0xFF, 0x00, 0x00);
    private Shape? _activeShape;
    private System.Windows.Point _start;

    public AnnotationEditorWindow(CaptureResult capture)
    {
        InitializeComponent();
        _original = capture;
        BaseImage.Source = WicImageEncoder.ToBitmapSource(capture);
        EditorCanvas.Width = capture.Width;
        EditorCanvas.Height = capture.Height;
        BaseImage.Width = capture.Width;
        BaseImage.Height = capture.Height;

        // Default tool: rectangle.
        ToolRectangle.IsChecked = true;
        WireToolButton(ToolSelect, EditorTool.Select);
        WireToolButton(ToolRectangle, EditorTool.Rectangle);
        WireToolButton(ToolEllipse, EditorTool.Ellipse);
        WireToolButton(ToolArrow, EditorTool.Arrow);
        WireToolButton(ToolLine, EditorTool.Line);
        WireToolButton(ToolPen, EditorTool.Pen);
        WireToolButton(ToolHighlighter, EditorTool.Highlighter);
        WireToolButton(ToolText, EditorTool.Text);
        WireToolButton(ToolCounter, EditorTool.Counter);
        WireToolButton(ToolBlur, EditorTool.Blur);
        WireToolButton(ToolCrop, EditorTool.Crop);
    }

    public CaptureResult? Result { get; private set; }

    private void WireToolButton(ToggleButton button, EditorTool tool)
    {
        button.Click += (_, _) =>
        {
            _activeTool = tool;
            foreach (var b in new[] { ToolSelect, ToolRectangle, ToolEllipse, ToolArrow, ToolLine, ToolPen, ToolHighlighter, ToolText, ToolCounter, ToolBlur, ToolCrop })
            {
                b.IsChecked = b == button;
            }

            StatusText.Text = $"Tool: {tool}";
        };
    }

    private double StrokeThickness => double.TryParse(
        (StrokeWidth.SelectedItem as ComboBoxItem)?.Content?.ToString(),
        out double t) ? t : 2;

    private Brush ColorBrush => new SolidColorBrush(_color) { Opacity = 1.0 };

    private void OnColorClick(object sender, MouseButtonEventArgs e)
    {
        var colors = new[]
        {
            Color.FromRgb(0xFF, 0x00, 0x00),
            Color.FromRgb(0xFF, 0x80, 0x00),
            Color.FromRgb(0xFF, 0xD7, 0x00),
            Color.FromRgb(0x00, 0xC8, 0x32),
            Color.FromRgb(0x00, 0x78, 0xD4),
            Color.FromRgb(0x6F, 0x42, 0xC1),
            Color.FromRgb(0x00, 0x00, 0x00),
            Color.FromRgb(0xFF, 0xFF, 0xFF),
        };
        int idx = Array.IndexOf(colors, _color);
        idx = (idx + 1) % colors.Length;
        _color = colors[idx];
        ColorSwatch.Background = new SolidColorBrush(_color);
    }

    private void OnCanvasMouseDown(object sender, MouseButtonEventArgs e)
    {
        _start = e.GetPosition(EditorCanvas);
        var thickness = StrokeThickness;
        var brush = ColorBrush;

        switch (_activeTool)
        {
            case EditorTool.Rectangle:
                _activeShape = new Rectangle
                {
                    Stroke = brush,
                    StrokeThickness = thickness,
                };
                break;
            case EditorTool.Ellipse:
                _activeShape = new Ellipse
                {
                    Stroke = brush,
                    StrokeThickness = thickness,
                };
                break;
            case EditorTool.Arrow:
            case EditorTool.Line:
                _activeShape = new Line
                {
                    Stroke = brush,
                    StrokeThickness = thickness,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                };
                break;
            case EditorTool.Pen:
                var pen = new Polyline
                {
                    Stroke = brush,
                    StrokeThickness = thickness,
                    StrokeLineJoin = PenLineJoin.Round,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Points = new PointCollection { _start },
                };
                _activeShape = pen;
                break;
            case EditorTool.Highlighter:
                var hi = new Polyline
                {
                    Stroke = new SolidColorBrush(Color.FromArgb(0x70, _color.R, _color.G, _color.B)),
                    StrokeThickness = Math.Max(thickness, 12),
                    StrokeLineJoin = PenLineJoin.Round,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Points = new PointCollection { _start },
                };
                _activeShape = hi;
                break;
            case EditorTool.Text:
                AddTextAnnotation(_start);
                return;
            case EditorTool.Counter:
                AddCounterAnnotation(_start);
                return;
            case EditorTool.Blur:
                _activeShape = new Rectangle
                {
                    Stroke = Brushes.Yellow,
                    StrokeDashArray = new DoubleCollection { 4, 4 },
                    StrokeThickness = 1,
                    Fill = new SolidColorBrush(Color.FromArgb(0x40, 0, 0, 0)),
                };
                break;
            case EditorTool.Crop:
                _activeShape = new Rectangle
                {
                    Stroke = Brushes.LimeGreen,
                    StrokeDashArray = new DoubleCollection { 6, 4 },
                    StrokeThickness = 2,
                };
                break;
            default:
                return;
        }

        if (_activeShape is not null)
        {
            EditorCanvas.Children.Add(_activeShape);
            _activeShape.CaptureMouse();
        }
    }

    private void OnCanvasMouseMove(object sender, MouseEventArgs e)
    {
        if (_activeShape is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var pt = e.GetPosition(EditorCanvas);

        switch (_activeShape)
        {
            case Rectangle:
            case Ellipse:
                LayoutAxisAlignedShape(_activeShape, _start, pt);
                break;
            case Line line:
                line.X1 = _start.X;
                line.Y1 = _start.Y;
                line.X2 = pt.X;
                line.Y2 = pt.Y;
                break;
            case Polyline poly:
                poly.Points.Add(pt);
                break;
        }
    }

    private void OnCanvasMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_activeShape is null)
        {
            return;
        }

        _activeShape.ReleaseMouseCapture();

        // Add arrow head as a separate shape if arrow tool.
        if (_activeTool == EditorTool.Arrow && _activeShape is Line line)
        {
            var head = BuildArrowHead(line, ColorBrush, StrokeThickness);
            EditorCanvas.Children.Add(head);
            _undo.Push(head);
        }

        _undo.Push(_activeShape);
        _redo.Clear();
        _activeShape = null;
    }

    private void AddTextAnnotation(System.Windows.Point at)
    {
        var box = new TextBox
        {
            Background = Brushes.Transparent,
            Foreground = ColorBrush,
            BorderBrush = Brushes.Gray,
            BorderThickness = new Thickness(1),
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            MinWidth = 80,
            AcceptsReturn = true,
            Padding = new Thickness(2),
        };
        Canvas.SetLeft(box, at.X);
        Canvas.SetTop(box, at.Y);
        EditorCanvas.Children.Add(box);
        box.Focus();
        _undo.Push(box);
        _redo.Clear();
    }

    private void AddCounterAnnotation(System.Windows.Point at)
    {
        int number = _counterAllocator.Next();
        double radius = 14;

        var ellipse = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Fill = ColorBrush,
            Stroke = Brushes.White,
            StrokeThickness = 2,
        };
        Canvas.SetLeft(ellipse, at.X - radius);
        Canvas.SetTop(ellipse, at.Y - radius);

        var label = new TextBlock
        {
            Text = number.ToString(),
            Foreground = Brushes.White,
            FontWeight = FontWeights.Bold,
            FontSize = 14,
            TextAlignment = TextAlignment.Center,
            Width = radius * 2,
        };
        Canvas.SetLeft(label, at.X - radius);
        Canvas.SetTop(label, at.Y - radius / 1.4);

        EditorCanvas.Children.Add(ellipse);
        EditorCanvas.Children.Add(label);
        _undo.Push(label);
        _undo.Push(ellipse);
        _redo.Clear();
    }

    private static Path BuildArrowHead(Line line, Brush stroke, double thickness)
    {
        // Build a simple triangular head pointing at (X2, Y2).
        double dx = line.X2 - line.X1;
        double dy = line.Y2 - line.Y1;
        double len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 0.001)
        {
            len = 0.001;
        }

        double nx = dx / len;
        double ny = dy / len;
        double px = -ny;
        double py = nx;
        double size = Math.Max(8, thickness * 4);

        var p1 = new System.Windows.Point(line.X2, line.Y2);
        var p2 = new System.Windows.Point(line.X2 - nx * size + px * size * 0.6, line.Y2 - ny * size + py * size * 0.6);
        var p3 = new System.Windows.Point(line.X2 - nx * size - px * size * 0.6, line.Y2 - ny * size - py * size * 0.6);

        var figure = new PathFigure { StartPoint = p1, IsClosed = true };
        figure.Segments.Add(new LineSegment(p2, true));
        figure.Segments.Add(new LineSegment(p3, true));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);

        return new Path
        {
            Fill = stroke,
            Stroke = stroke,
            StrokeThickness = thickness,
            Data = geometry,
        };
    }

    private static void LayoutAxisAlignedShape(Shape shape, System.Windows.Point a, System.Windows.Point b)
    {
        double x = Math.Min(a.X, b.X);
        double y = Math.Min(a.Y, b.Y);
        double w = Math.Abs(b.X - a.X);
        double h = Math.Abs(b.Y - a.Y);
        Canvas.SetLeft(shape, x);
        Canvas.SetTop(shape, y);
        shape.Width = w;
        shape.Height = h;
    }

    // ───── Toolbar handlers ─────

    private void OnUndo(object sender, RoutedEventArgs e) => UndoOne();

    private void OnRedo(object sender, RoutedEventArgs e) => RedoOne();

    private void OnClear(object sender, RoutedEventArgs e)
    {
        var snapshot = EditorCanvas.Children.OfType<UIElement>().ToList();
        EditorCanvas.Children.Clear();
        _undo.Clear();
        _redo.Clear();
        _counterAllocator.Reset();
        StatusText.Text = $"Cleared {snapshot.Count} annotation(s).";
    }

    private void OnAccept(object sender, RoutedEventArgs e)
    {
        Result = FlattenToCapture();
        DialogResult = true;
        Close();
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // No-op; closing is handled by the buttons.
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
        bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
        if (ctrl && shift && e.Key == Key.Z)
        {
            RedoOne();
            e.Handled = true;
        }
        else if (ctrl && e.Key == Key.Z)
        {
            UndoOne();
            e.Handled = true;
        }
        else if (ctrl && e.Key == Key.Y)
        {
            RedoOne();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            OnCancel(sender, new RoutedEventArgs());
        }
        else if (ctrl && e.Key == Key.S)
        {
            OnAccept(sender, new RoutedEventArgs());
            e.Handled = true;
        }
    }

    private void UndoOne()
    {
        if (_undo.Count == 0)
        {
            return;
        }

        var last = _undo.Pop();
        EditorCanvas.Children.Remove(last);
        _redo.Push(last);
    }

    private void RedoOne()
    {
        if (_redo.Count == 0)
        {
            return;
        }

        var last = _redo.Pop();
        EditorCanvas.Children.Add(last);
        _undo.Push(last);
    }

    private CaptureResult FlattenToCapture()
    {
        // Render the base image plus all annotations into a fresh bitmap.
        var rtb = new RenderTargetBitmap(_original.Width, _original.Height, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(CanvasContainer);

        // Convert RTB → Bgra32 raw bytes.
        var formatted = new FormatConvertedBitmap(rtb, PixelFormats.Bgra32, null, 0);
        int stride = formatted.PixelWidth * 4;
        byte[] pixels = new byte[stride * formatted.PixelHeight];
        formatted.CopyPixels(pixels, stride, 0);

        return new CaptureResult(
            region: _original.Region,
            width: formatted.PixelWidth,
            height: formatted.PixelHeight,
            pixelFormat: CapturePixelFormat.Bgra32,
            pixelData: pixels,
            stride: stride,
            capturedAtUtc: _original.CapturedAtUtc,
            window: _original.Window);
    }

    private enum EditorTool
    {
        Select,
        Rectangle,
        Ellipse,
        Arrow,
        Line,
        Pen,
        Highlighter,
        Text,
        Counter,
        Blur,
        Crop,
    }
}
