using System.Collections.Specialized;
using System.Windows;
using System.Windows.Threading;
using SnapForge.Core.Capture;
using SnapForge.Core.Imaging;

namespace SnapForge.Services;

/// <summary>
/// Clipboard implementation backed by <see cref="Clipboard"/>. All access is
/// marshalled to the WPF dispatcher because <c>OleSetClipboard</c> requires
/// an STA thread; calling it from a background thread otherwise throws COMException.
/// </summary>
public sealed class WpfClipboardService : IClipboardService
{
    public Task SetImageAsync(CaptureResult capture, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);
        cancellationToken.ThrowIfCancellationRequested();

        var source = WicImageEncoder.ToBitmapSource(capture);
        return RunOnDispatcherAsync(() => Clipboard.SetImage(source));
    }

    public Task SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        cancellationToken.ThrowIfCancellationRequested();
        return RunOnDispatcherAsync(() => Clipboard.SetText(text));
    }

    public Task SetFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        cancellationToken.ThrowIfCancellationRequested();

        return RunOnDispatcherAsync(() =>
        {
            var collection = new StringCollection { filePath };
            Clipboard.SetFileDropList(collection);
        });
    }

    private static Task RunOnDispatcherAsync(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher
            ?? Dispatcher.CurrentDispatcher;

        if (dispatcher.CheckAccess())
        {
            action();
            return Task.CompletedTask;
        }

        return dispatcher.InvokeAsync(action).Task;
    }
}
