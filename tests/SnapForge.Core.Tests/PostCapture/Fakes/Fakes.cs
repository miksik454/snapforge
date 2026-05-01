using SnapForge.Core.Capture;
using SnapForge.Core.Imaging;
using SnapForge.Core.Ocr;
using SnapForge.Core.PostCapture;
using SnapForge.Core.Settings;

namespace SnapForge.Core.Tests.PostCapture.Fakes;

internal sealed class FakeSettingsStore : ISettingsStore
{
    private SnapForgeSettings _current;

    public FakeSettingsStore(SnapForgeSettings initial)
    {
        _current = initial.Clone();
    }

    public Task<SnapForgeSettings> LoadAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(_current.Clone());

    public Task SaveAsync(SnapForgeSettings settings, CancellationToken cancellationToken = default)
    {
        _current = settings.Clone();
        return Task.CompletedTask;
    }
}

internal sealed class FakeFileSystem : IFileSystem
{
    public HashSet<string> ExistingFiles { get; } = new();

    public List<string> WrittenFiles { get; } = new();

    public List<string> CreatedDirectories { get; } = new();

    public bool FileExists(string path) => ExistingFiles.Contains(path);

    public void CreateDirectory(string path) => CreatedDirectories.Add(path);

    public Stream CreateFile(string path)
    {
        WrittenFiles.Add(path);
        ExistingFiles.Add(path);
        return new MemoryStream();
    }
}

internal sealed class FakeEncoder : IImageEncoder
{
    public int EncodeCount { get; private set; }

    public bool ThrowOnEncode { get; set; }

    public Task EncodeAsync(
        CaptureResult capture,
        Stream destination,
        ImageFormat format,
        ImageEncoderOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (ThrowOnEncode)
        {
            throw new InvalidOperationException("synthetic encoder failure");
        }

        EncodeCount++;
        // Pretend to write a few bytes so callers see a non-empty stream.
        destination.WriteByte(0xFF);
        return Task.CompletedTask;
    }
}

internal sealed class FakeClipboard : IClipboardService
{
    public int ImageCopies { get; private set; }

    public List<string> TextCopies { get; } = new();

    public List<string> FilesCopied { get; } = new();

    public Task SetImageAsync(CaptureResult capture, CancellationToken cancellationToken = default)
    {
        ImageCopies++;
        return Task.CompletedTask;
    }

    public Task SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        TextCopies.Add(text);
        return Task.CompletedTask;
    }

    public Task SetFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        FilesCopied.Add(filePath);
        return Task.CompletedTask;
    }
}

internal sealed class FakeOcr : IOcrService
{
    public OcrResult NextResult { get; set; } = new("", 0, "en-US", Array.Empty<OcrLine>());

    public string? LastLanguageTag { get; private set; }

    public IReadOnlyList<OcrLanguage> GetAvailableLanguages()
        => new[] { new OcrLanguage("en-US", "English"), new OcrLanguage("ru-RU", "Russian") };

    public Task<OcrResult> RecognizeAsync(
        CaptureResult capture, string? languageTag = null, CancellationToken cancellationToken = default)
    {
        LastLanguageTag = languageTag;
        return Task.FromResult(NextResult);
    }
}

internal sealed class FakeNotifications : INotificationService
{
    public int SavedShown { get; private set; }

    public int CopiedShown { get; private set; }

    public int OcrShown { get; private set; }

    public int ErrorsShown { get; private set; }

    public int ShutterPlayed { get; private set; }

    public Task ShowCaptureSavedAsync(string filePath, CancellationToken cancellationToken = default)
    {
        SavedShown++;
        return Task.CompletedTask;
    }

    public Task ShowCaptureCopiedAsync(CancellationToken cancellationToken = default)
    {
        CopiedShown++;
        return Task.CompletedTask;
    }

    public Task ShowOcrCopiedAsync(int characterCount, CancellationToken cancellationToken = default)
    {
        OcrShown++;
        return Task.CompletedTask;
    }

    public Task ShowErrorAsync(string title, string message, CancellationToken cancellationToken = default)
    {
        ErrorsShown++;
        return Task.CompletedTask;
    }

    public Task PlayShutterSoundAsync(CancellationToken cancellationToken = default)
    {
        ShutterPlayed++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeEditor : IAnnotationEditor
{
    public bool ReturnNull { get; set; }

    public Task<CaptureResult?> EditAsync(CaptureResult capture, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<CaptureResult?>(ReturnNull ? null : capture);
    }
}

internal sealed class FakeDefaultDirectoryProvider : IDefaultDirectoryProvider
{
    private readonly string _path;

    public FakeDefaultDirectoryProvider(string path) => _path = path;

    public string GetDefaultOutputDirectory() => _path;
}
