using System.Windows;
using Microsoft.Extensions.Logging;
using SnapForge.Core.Capture;
using SnapForge.Core.PostCapture;
using SnapForge.Core.Settings;
using SnapForge.Views;

namespace SnapForge.Services;

/// <summary>
/// The "front door" for taking a screenshot. Knows how to:
///   • show the region overlay,
///   • pick the right monitor / window,
///   • call the platform capture service,
///   • run the post-capture pipeline,
///   • surface errors.
/// </summary>
public sealed class CaptureCoordinator
{
    private readonly IScreenCaptureService _captureService;
    private readonly PostCapturePipeline _pipeline;
    private readonly ISettingsStore _settingsStore;
    private readonly INotificationService _notifications;
    private readonly ILogger<CaptureCoordinator> _logger;

    private int _busy;

    public CaptureCoordinator(
        IScreenCaptureService captureService,
        PostCapturePipeline pipeline,
        ISettingsStore settingsStore,
        INotificationService notifications,
        ILogger<CaptureCoordinator> logger)
    {
        _captureService = captureService;
        _pipeline = pipeline;
        _settingsStore = settingsStore;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task TriggerAsync(CaptureMode mode, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1)
        {
            _logger.LogDebug("Capture already in progress; ignoring {Mode}.", mode);
            return;
        }

        try
        {
            var request = await ResolveRequestAsync(mode, cancellationToken).ConfigureAwait(false);
            if (request is null)
            {
                return;
            }

            var settings = await _settingsStore.LoadAsync(cancellationToken).ConfigureAwait(false);
            request = request with { IncludeCursor = settings.IncludeCursor };

            using var capture = await _captureService
                .CaptureAsync(request, cancellationToken)
                .ConfigureAwait(false);

            await _pipeline.RunAsync(capture, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // User cancelled; nothing to surface.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Capture failed for mode {Mode}.", mode);
            await _notifications
                .ShowErrorAsync("Capture failed", ex.Message, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    private async Task<CaptureRequest?> ResolveRequestAsync(CaptureMode mode, CancellationToken cancellationToken)
    {
        switch (mode)
        {
            case CaptureMode.Region:
            {
                var region = await ShowRegionOverlayAsync().ConfigureAwait(false);
                if (region is null)
                {
                    return null;
                }

                return new CaptureRequest(CaptureMode.Region, Region: region);
            }

            case CaptureMode.LastRegion:
            {
                var settings = await _settingsStore.LoadAsync(cancellationToken).ConfigureAwait(false);
                if (settings.LastRegion is null)
                {
                    return new CaptureRequest(CaptureMode.AllMonitors);
                }

                return new CaptureRequest(CaptureMode.LastRegion, Region: settings.LastRegion);
            }

            case CaptureMode.Window:
            {
                // Single-shot: we capture whatever window is foreground at the moment.
                var monitors = _captureService.GetMonitors();
                _ = monitors;
                var fg = Interop.WindowEnumerator.GetForegroundWindowInfo();
                if (fg is null)
                {
                    return new CaptureRequest(CaptureMode.AllMonitors);
                }

                return new CaptureRequest(CaptureMode.Window, Window: fg);
            }

            default:
                return new CaptureRequest(mode);
        }
    }

    private async Task<CaptureRegion?> ShowRegionOverlayAsync()
    {
        // Run the overlay on the dispatcher; it returns null when the user
        // cancels with Escape or right-clicks.
        return await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            var overlay = new RegionSelectionWindow(_captureService.GetMonitors());
            bool? ok = overlay.ShowDialog();
            return ok == true ? overlay.SelectedRegion : null;
        }).Task.ConfigureAwait(false);
    }
}
