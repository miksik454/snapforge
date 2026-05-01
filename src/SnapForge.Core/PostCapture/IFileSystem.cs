namespace SnapForge.Core.PostCapture;

/// <summary>
/// Tiny abstraction over the bits of <see cref="System.IO"/> we hit, so the
/// pipeline can be unit-tested without touching disk.
/// </summary>
public interface IFileSystem
{
    bool FileExists(string path);

    void CreateDirectory(string path);

    Stream CreateFile(string path);
}
