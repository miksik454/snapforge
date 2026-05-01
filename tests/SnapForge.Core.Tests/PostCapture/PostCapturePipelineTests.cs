using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using SnapForge.Core.Capture;
using SnapForge.Core.Imaging;
using SnapForge.Core.Ocr;
using SnapForge.Core.PostCapture;
using SnapForge.Core.Settings;
using SnapForge.Core.Tests.PostCapture.Fakes;

namespace SnapForge.Core.Tests.PostCapture;

public class PostCapturePipelineTests
{
    private static CaptureResult MakeCapture(int w = 100, int h = 50)
    {
        return new CaptureResult(
            new CaptureRegion(0, 0, w, h),
            w, h,
            CapturePixelFormat.Bgra32,
            new byte[w * h * 4],
            stride: w * 4,
            capturedAtUtc: new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc));
    }

    private static (PostCapturePipeline pipeline, FakeSettingsStore settings, FakeFileSystem fs,
        FakeClipboard clipboard, FakeNotifications notifications, FakeOcr ocr, FakeEditor editor, FakeEncoder encoder)
        Build(SnapForgeSettings? configured = null)
    {
        var settings = new FakeSettingsStore(configured ?? new SnapForgeSettings());
        var fs = new FakeFileSystem();
        var clipboard = new FakeClipboard();
        var notifications = new FakeNotifications();
        var ocr = new FakeOcr();
        var editor = new FakeEditor();
        var encoder = new FakeEncoder();
        var dirs = new FakeDefaultDirectoryProvider("/tmp/shots");

        var pipeline = new PostCapturePipeline(
            settings, encoder, clipboard, ocr, notifications, editor, fs, dirs,
            NullLogger<PostCapturePipeline>.Instance);
        return (pipeline, settings, fs, clipboard, notifications, ocr, editor, encoder);
    }

    [Fact]
    public async Task Default_Settings_SaveCopyNotify()
    {
        var (pipeline, settings, fs, clipboard, notifications, _, _, encoder) = Build();

        var outcome = await pipeline.RunAsync(MakeCapture());

        outcome.Cancelled.Should().BeFalse();
        outcome.SavedFilePath.Should().NotBeNull();
        outcome.ImageCopied.Should().BeTrue();
        encoder.EncodeCount.Should().Be(1);
        clipboard.ImageCopies.Should().Be(1);
        notifications.SavedShown.Should().Be(1);
        fs.WrittenFiles.Should().ContainSingle();
        // Default counter should have been bumped from 1 to 2 and persisted.
        (await settings.LoadAsync()).FileCounter.Should().Be(2);
    }

    [Fact]
    public async Task SavedFile_UsesTemplateAndExtension()
    {
        var configured = new SnapForgeSettings
        {
            FileNameTemplate = "shot_{counter:0000}",
            ImageFormat = ImageFormat.Jpeg,
            FileCounter = 7,
            PostCapturePipeline = new List<PostCaptureAction> { PostCaptureAction.SaveToDisk },
        };
        var (pipeline, _, fs, _, _, _, _, _) = Build(configured);

        var outcome = await pipeline.RunAsync(MakeCapture());

        outcome.SavedFilePath.Should().Be(Path.Combine("/tmp/shots", "shot_0007.jpg"));
        fs.WrittenFiles.Should().ContainSingle().Which.Should().EndWith("shot_0007.jpg");
    }

    [Fact]
    public async Task SaveCollision_PicksUniqueName()
    {
        var configured = new SnapForgeSettings
        {
            FileNameTemplate = "fixed",
            ImageFormat = ImageFormat.Png,
            PostCapturePipeline = new List<PostCaptureAction> { PostCaptureAction.SaveToDisk },
        };
        var (pipeline, _, fs, _, _, _, _, _) = Build(configured);

        // Pre-seed a colliding file.
        fs.ExistingFiles.Add(Path.Combine("/tmp/shots", "fixed.png"));

        var outcome = await pipeline.RunAsync(MakeCapture());

        outcome.SavedFilePath.Should().Be(Path.Combine("/tmp/shots", "fixed (2).png"));
    }

    [Fact]
    public async Task EditorCancellation_AbortsPipeline()
    {
        var configured = new SnapForgeSettings
        {
            PostCapturePipeline = new List<PostCaptureAction>
            {
                PostCaptureAction.OpenInEditor,
                PostCaptureAction.SaveToDisk,
                PostCaptureAction.CopyImageToClipboard,
            },
        };
        var (pipeline, _, fs, clipboard, _, _, editor, _) = Build(configured);
        editor.ReturnNull = true;

        var outcome = await pipeline.RunAsync(MakeCapture());

        outcome.Cancelled.Should().BeTrue();
        fs.WrittenFiles.Should().BeEmpty();
        clipboard.ImageCopies.Should().Be(0);
    }

    [Fact]
    public async Task RunOcr_CopiesTextAndNotifies()
    {
        var configured = new SnapForgeSettings
        {
            OcrLanguageTag = "ru-RU",
            PostCapturePipeline = new List<PostCaptureAction> { PostCaptureAction.RunOcrToClipboard },
        };
        var (pipeline, _, _, clipboard, notifications, ocr, _, _) = Build(configured);
        ocr.NextResult = new OcrResult("hello world", 0.95, "ru-RU", Array.Empty<OcrLine>());

        var outcome = await pipeline.RunAsync(MakeCapture());

        outcome.OcrText.Should().Be("hello world");
        clipboard.TextCopies.Should().ContainSingle().Which.Should().Be("hello world");
        notifications.OcrShown.Should().Be(1);
        ocr.LastLanguageTag.Should().Be("ru-RU");
    }

    [Fact]
    public async Task FailureInOneStep_DoesNotAbortLater_Steps()
    {
        var configured = new SnapForgeSettings
        {
            PostCapturePipeline = new List<PostCaptureAction>
            {
                PostCaptureAction.SaveToDisk,
                PostCaptureAction.CopyImageToClipboard,
                PostCaptureAction.ShowNotification,
            },
        };
        var (pipeline, _, _, clipboard, notifications, _, _, encoder) = Build(configured);
        encoder.ThrowOnEncode = true;

        var outcome = await pipeline.RunAsync(MakeCapture());

        outcome.Errors.Should().HaveCount(1);
        outcome.Errors[0].Should().Contain("SaveToDisk");
        clipboard.ImageCopies.Should().Be(1);
        notifications.CopiedShown.Should().Be(1);
    }

    [Fact]
    public async Task CopyFilePath_UsesPreviouslySavedPath()
    {
        var configured = new SnapForgeSettings
        {
            FileNameTemplate = "x",
            PostCapturePipeline = new List<PostCaptureAction>
            {
                PostCaptureAction.SaveToDisk,
                PostCaptureAction.CopyFilePathToClipboard,
            },
        };
        var (pipeline, _, _, clipboard, _, _, _, _) = Build(configured);

        var outcome = await pipeline.RunAsync(MakeCapture());

        clipboard.FilesCopied.Should().ContainSingle().Which.Should().Be(outcome.SavedFilePath);
    }
}
