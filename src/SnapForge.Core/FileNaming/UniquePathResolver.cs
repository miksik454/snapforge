namespace SnapForge.Core.FileNaming;

/// <summary>
/// Ensures the destination file path is unique by appending <c>(2)</c>, <c>(3)</c>, …
/// before the extension when the file already exists.
/// </summary>
public static class UniquePathResolver
{
    /// <summary>
    /// Returns a path that does not yet exist on disk. If <paramref name="desiredPath"/>
    /// is free, it is returned unchanged.
    /// </summary>
    /// <param name="desiredPath">Path the caller would like to use.</param>
    /// <param name="exists">Existence probe; pass <see cref="File.Exists(string)"/> in production.</param>
    /// <param name="maxAttempts">Safety cap on how many suffixes to try.</param>
    public static string Resolve(string desiredPath, Func<string, bool> exists, int maxAttempts = 1000)
    {
        ArgumentException.ThrowIfNullOrEmpty(desiredPath);
        ArgumentNullException.ThrowIfNull(exists);

        if (!exists(desiredPath))
        {
            return desiredPath;
        }

        string? directory = Path.GetDirectoryName(desiredPath);
        string nameWithoutExt = Path.GetFileNameWithoutExtension(desiredPath);
        string extension = Path.GetExtension(desiredPath);

        for (int i = 2; i <= maxAttempts + 1; i++)
        {
            string candidateName = $"{nameWithoutExt} ({i}){extension}";
            string candidate = string.IsNullOrEmpty(directory)
                ? candidateName
                : Path.Combine(directory, candidateName);

            if (!exists(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            $"Could not find a unique file name for '{desiredPath}' within {maxAttempts} attempts.");
    }
}
