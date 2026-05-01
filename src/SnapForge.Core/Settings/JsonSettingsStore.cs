using System.Text.Json;
using System.Text.Json.Serialization;

namespace SnapForge.Core.Settings;

/// <summary>
/// File-system-backed <see cref="ISettingsStore"/>. Writes are atomic
/// (write-to-temp + rename) so a crash mid-write cannot corrupt settings.
/// </summary>
public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonSettingsStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    public string Path => _path;

    public async Task<SnapForgeSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_path))
            {
                return new SnapForgeSettings();
            }

            await using var stream = File.OpenRead(_path);
            var settings = await JsonSerializer
                .DeserializeAsync<SnapForgeSettings>(stream, SerializerOptions, cancellationToken)
                .ConfigureAwait(false);
            return settings ?? new SnapForgeSettings();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(SnapForgeSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string? directory = System.IO.Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = _path + ".tmp";

            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer
                    .SerializeAsync(stream, settings, SerializerOptions, cancellationToken)
                    .ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            // File.Move with overwrite is atomic on Windows when the target is on the same volume.
            File.Move(tempPath, _path, overwrite: true);
        }
        finally
        {
            _gate.Release();
        }
    }
}
