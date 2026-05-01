namespace SnapForge.Core.PostCapture;

/// <summary>Default <see cref="IFileSystem"/> implementation backed by <see cref="System.IO"/>.</summary>
public sealed class SystemFileSystem : IFileSystem
{
    public bool FileExists(string path) => File.Exists(path);

    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public Stream CreateFile(string path) => File.Create(path);
}
