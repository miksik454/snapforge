namespace SnapForge.Core.Settings;

/// <summary>
/// Persists <see cref="SnapForgeSettings"/>. The default file-system implementation
/// writes to <c>%APPDATA%\SnapForge\settings.json</c>; tests can substitute an in-memory store.
/// </summary>
public interface ISettingsStore
{
    Task<SnapForgeSettings> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(SnapForgeSettings settings, CancellationToken cancellationToken = default);
}
