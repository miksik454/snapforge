using System.IO;
using System.Media;
using System.Windows;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using SnapForge.Core.PostCapture;

namespace SnapForge.Services;

/// <summary>
/// Surfaces capture-completion feedback through the tray balloon and a
/// system shutter sound.
/// </summary>
public sealed class TrayNotificationService : INotificationService
{
    private readonly Tray.TrayHost _trayHost;

    public TrayNotificationService(Tray.TrayHost trayHost)
    {
        _trayHost = trayHost;
    }

    public Task ShowCaptureSavedAsync(string filePath, CancellationToken cancellationToken = default)
    {
        return ShowAsync("Screenshot saved", Path.GetFileName(filePath));
    }

    public Task ShowCaptureCopiedAsync(CancellationToken cancellationToken = default)
    {
        return ShowAsync("Screenshot copied", "Image is on the clipboard.");
    }

    public Task ShowOcrCopiedAsync(int characterCount, CancellationToken cancellationToken = default)
    {
        return ShowAsync("OCR finished", $"Copied {characterCount} characters to the clipboard.");
    }

    public Task ShowErrorAsync(string title, string message, CancellationToken cancellationToken = default)
    {
        return ShowAsync(title, message, error: true);
    }

    public Task PlayShutterSoundAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            SystemSounds.Asterisk.Play();
        }
        catch
        {
            // Some sessions disable system sounds; ignore.
        }

        return Task.CompletedTask;
    }

    private Task ShowAsync(string title, string message, bool error = false)
    {
        if (_trayHost.Icon is null)
        {
            return Task.CompletedTask;
        }

        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            try
            {
                _trayHost.Icon.ShowNotification(
                    title: title,
                    message: message,
                    icon: error ? NotificationIcon.Error : NotificationIcon.Info);
            }
            catch
            {
                // Toasts can fail in restrictive sessions; never let them crash the pipeline.
            }
        }).Task;
    }
}
