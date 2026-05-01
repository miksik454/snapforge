using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SnapForge.Core.Capture;
using SnapForge.Services;

namespace SnapForge.Views;

/// <summary>
/// Full-screen overlay used to drag-select a capture region.
/// Borders are highlighted, the rest of the screen is dimmed,
/// and a readout shows live size while the user drags.
/// </summary>
public partial class RegionSelectionWindow : Window
{
    private readonly IReadOnlyList<MonitorInfo> _monitors;
    private CaptureRegion _virtualBounds;
    private bool _dragging;
    private System.Windows.Point _start;
    private System.Windows.Point _current;

    public RegionSelectionWindow(IReadOnlyList<MonitorInfo> monitors)
    {
        InitializeComponent();
        _monitors = monitors;
        _virtualBounds = ComputeVirtualBounds(monitors);
    }

    /// <summary>The chosen region in virtual-desktop coordinates, or null when cancelled.</summary>
    public CaptureRegion? SelectedRegion { get; private set; }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Stretch across the full virtual desktop.
        Left = _virtualBounds.X;
        Top = _virtualBounds.Y;
        Width = _virtualBounds.Width;
        Height = _virtualBounds.Height;

        FullRect.Rect = new Rect(0, 0, Width, Height);
        HoleRect.Rect = Rect.Empty;

        try
        {
            DesktopImage.Source = DesktopSnapshot.Capture(_virtualBounds);
        }
        catch
        {
            DesktopImage.Source = null;
        }

        Activate();
        Focus();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragging = true;
        _start = e.GetPosition(this);
        _current = _start;
        SelectionBorder.Visibility = Visibility.Visible;
        ReadoutBorder.Visibility = Visibility.Visible;
        UpdateSelection();
        CaptureMouse();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        _current = e.GetPosition(this);
        UpdateSelection();
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        _dragging = false;
        ReleaseMouseCapture();

        var local = NormalizeRect(_start, _current);
        if (local.Width < 2 || local.Height < 2)
        {
            DialogResult = false;
            Close();
            return;
        }

        // Convert from window-local DIPs to physical virtual-desktop pixels.
        var dpi = VisualTreeHelper.GetDpi(this);
        int x = (int)Math.Round(local.X * dpi.DpiScaleX) + _virtualBounds.X;
        int y = (int)Math.Round(local.Y * dpi.DpiScaleY) + _virtualBounds.Y;
        int w = (int)Math.Round(local.Width * dpi.DpiScaleX);
        int h = (int)Math.Round(local.Height * dpi.DpiScaleY);

        SelectedRegion = new CaptureRegion(x, y, w, h);
        DialogResult = true;
        Close();
    }

    private void OnMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void UpdateSelection()
    {
        var rect = NormalizeRect(_start, _current);

        Canvas.SetLeft(SelectionBorder, rect.X);
        Canvas.SetTop(SelectionBorder, rect.Y);
        SelectionBorder.Width = rect.Width;
        SelectionBorder.Height = rect.Height;

        HoleRect.Rect = rect;

        var dpi = VisualTreeHelper.GetDpi(this);
        int wPx = (int)Math.Round(rect.Width * dpi.DpiScaleX);
        int hPx = (int)Math.Round(rect.Height * dpi.DpiScaleY);
        ReadoutSize.Text = $"{wPx} × {hPx} px";

        // Position readout near the selection without occluding it.
        double readoutX = Math.Min(rect.X + rect.Width + 8, ActualWidth - 200);
        double readoutY = Math.Max(rect.Y - 8, 0);
        ReadoutBorder.Margin = new Thickness(readoutX, readoutY, 0, 0);
    }

    private static Rect NormalizeRect(System.Windows.Point a, System.Windows.Point b)
    {
        double x = Math.Min(a.X, b.X);
        double y = Math.Min(a.Y, b.Y);
        double w = Math.Abs(b.X - a.X);
        double h = Math.Abs(b.Y - a.Y);
        return new Rect(x, y, w, h);
    }

    private static CaptureRegion ComputeVirtualBounds(IReadOnlyList<MonitorInfo> monitors)
    {
        if (monitors.Count == 0)
        {
            return new CaptureRegion(0, 0, (int)SystemParameters.PrimaryScreenWidth, (int)SystemParameters.PrimaryScreenHeight);
        }

        int left = monitors.Min(m => m.Bounds.X);
        int top = monitors.Min(m => m.Bounds.Y);
        int right = monitors.Max(m => m.Bounds.Right);
        int bottom = monitors.Max(m => m.Bounds.Bottom);
        return new CaptureRegion(left, top, right - left, bottom - top);
    }
}
