using System.Windows;
using SnapForge.Core.Capture;
using SnapForge.Core.PostCapture;
using SnapForge.Views;

namespace SnapForge.Services;

/// <summary>
/// Bridges <see cref="IAnnotationEditor"/> to the WPF
/// <see cref="AnnotationEditorWindow"/>. Marshals to the dispatcher.
/// </summary>
public sealed class WpfAnnotationEditor : IAnnotationEditor
{
    public Task<CaptureResult?> EditAsync(CaptureResult capture, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(capture);
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            var window = new AnnotationEditorWindow(capture);
            bool? result = window.ShowDialog();
            return result == true ? window.Result : null;
        }).Task;
    }
}
