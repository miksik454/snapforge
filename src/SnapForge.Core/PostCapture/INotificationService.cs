namespace SnapForge.Core.PostCapture;

/// <summary>
/// Surfaces capture-completion feedback to the user (toast / tray balloon / sound).
/// </summary>
public interface INotificationService
{
    Task ShowCaptureSavedAsync(string filePath, CancellationToken cancellationToken = default);

    Task ShowCaptureCopiedAsync(CancellationToken cancellationToken = default);

    Task ShowOcrCopiedAsync(int characterCount, CancellationToken cancellationToken = default);

    Task ShowErrorAsync(string title, string message, CancellationToken cancellationToken = default);

    Task PlayShutterSoundAsync(CancellationToken cancellationToken = default);
}
