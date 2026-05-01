namespace SnapForge.Core.PostCapture;

/// <summary>
/// Resolves the default output directory under the user's <c>Pictures</c> folder.
/// </summary>
public sealed class DefaultDirectoryProvider : IDefaultDirectoryProvider
{
    public const string FolderName = "SnapForge";

    public string GetDefaultOutputDirectory()
    {
        string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        if (string.IsNullOrWhiteSpace(pictures))
        {
            pictures = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        return Path.Combine(pictures, FolderName);
    }
}
