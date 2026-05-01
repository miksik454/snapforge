using FluentAssertions;
using SnapForge.Core.Capture;
using SnapForge.Core.Imaging;
using SnapForge.Core.Settings;

namespace SnapForge.Core.Tests.Settings;

public class JsonSettingsStoreTests : IDisposable
{
    private readonly string _dir;

    public JsonSettingsStoreTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "snapforge-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    [Fact]
    public async Task Load_ReturnsDefaults_WhenFileMissing()
    {
        var store = new JsonSettingsStore(Path.Combine(_dir, "settings.json"));
        var settings = await store.LoadAsync();

        settings.SchemaVersion.Should().Be(1);
        settings.PostCapturePipeline.Should().Contain(PostCaptureAction.SaveToDisk);
        settings.Hotkeys.Should().NotBeEmpty();
    }

    [Fact]
    public async Task SaveThenLoad_RoundTripsAllFields()
    {
        string path = Path.Combine(_dir, "settings.json");
        var store = new JsonSettingsStore(path);

        var original = new SnapForgeSettings
        {
            OutputDirectory = @"C:\Shots",
            FileNameTemplate = "{date}_{counter:0000}",
            ImageFormat = ImageFormat.Jpeg,
            JpegQuality = 80,
            IncludeCursor = true,
            LaunchOnStartup = true,
            OcrLanguageTag = "ru-RU",
            FileCounter = 42,
            LastRegion = new CaptureRegion(10, 20, 300, 400),
            PostCapturePipeline = new List<PostCaptureAction>
            {
                PostCaptureAction.OpenInEditor,
                PostCaptureAction.SaveToDisk,
                PostCaptureAction.RunOcrToClipboard,
            },
        };

        await store.SaveAsync(original);
        var loaded = await store.LoadAsync();

        loaded.OutputDirectory.Should().Be(original.OutputDirectory);
        loaded.FileNameTemplate.Should().Be(original.FileNameTemplate);
        loaded.ImageFormat.Should().Be(ImageFormat.Jpeg);
        loaded.JpegQuality.Should().Be(80);
        loaded.IncludeCursor.Should().BeTrue();
        loaded.LaunchOnStartup.Should().BeTrue();
        loaded.OcrLanguageTag.Should().Be("ru-RU");
        loaded.FileCounter.Should().Be(42);
        loaded.LastRegion.Should().Be(new CaptureRegion(10, 20, 300, 400));
        loaded.PostCapturePipeline.Should().Equal(original.PostCapturePipeline);
    }

    [Fact]
    public async Task Save_CreatesParentDirectories()
    {
        string nested = Path.Combine(_dir, "deeply", "nested", "settings.json");
        var store = new JsonSettingsStore(nested);

        await store.SaveAsync(new SnapForgeSettings());

        File.Exists(nested).Should().BeTrue();
    }

    [Fact]
    public async Task Save_IsAtomic_TempFileDoesNotLinger()
    {
        string path = Path.Combine(_dir, "settings.json");
        var store = new JsonSettingsStore(path);
        await store.SaveAsync(new SnapForgeSettings());

        File.Exists(path + ".tmp").Should().BeFalse();
    }
}
