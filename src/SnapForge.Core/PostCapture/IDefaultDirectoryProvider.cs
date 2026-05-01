namespace SnapForge.Core.PostCapture;

/// <summary>
/// Resolves the default output directory for screenshots when the user has
/// not configured one. The Windows implementation returns
/// <c>%USERPROFILE%\Pictures\SnapForge</c>; tests can override.
/// </summary>
public interface IDefaultDirectoryProvider
{
    string GetDefaultOutputDirectory();
}
