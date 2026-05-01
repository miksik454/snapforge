using FluentAssertions;
using SnapForge.Core.Capture;
using SnapForge.Core.FileNaming;

namespace SnapForge.Core.Tests.FileNaming;

public class FileNameTemplateTests
{
    private static readonly DateTime Timestamp = new(2026, 5, 1, 14, 30, 45, DateTimeKind.Local);

    private static FileNameContext Context(int counter = 1, string? title = null, string? proc = null)
        => new(Timestamp, counter, CaptureMode.Region, 1920, 1080,
            WindowTitle: title, ProcessName: proc, UserName: "alice", MachineName: "PC");

    [Fact]
    public void Render_ResolvesDateAndTimeWithDefaults()
    {
        var template = new FileNameTemplate("{date}_{time}");
        string result = template.Render(Context());
        result.Should().Be("2026-05-01_143045");
    }

    [Fact]
    public void Render_HonorsExplicitFormatStrings()
    {
        var template = new FileNameTemplate("{date:yyyyMMdd}__{time:HH-mm}");
        string result = template.Render(Context());
        result.Should().Be("20260501__14-30");
    }

    [Fact]
    public void Render_ZeroPadsCounter()
    {
        var template = new FileNameTemplate("shot_{counter:0000}");
        string result = template.Render(Context(counter: 7));
        result.Should().Be("shot_0007");
    }

    [Fact]
    public void Render_FillsWindowAndProcessFields()
    {
        var template = new FileNameTemplate("{process}-{window}");
        string result = template.Render(Context(title: "My Document - Editor", proc: "notepad"));
        result.Should().Be("notepad-My Document - Editor");
    }

    [Theory]
    [InlineData("hello/world", "hello_world")]
    [InlineData("a:b*c?d|e", "a_b_c_d_e")]
    [InlineData("trailing.   ", "trailing")]
    [InlineData("", "")]
    public void Sanitize_ScrubsInvalidChars(string input, string expected)
    {
        FileNameTemplate.Sanitize(input).Should().Be(expected);
    }

    [Fact]
    public void Sanitize_NeverReturnsEmptyForNonEmptyInput()
    {
        FileNameTemplate.Sanitize("...").Should().Be("_");
    }

    [Fact]
    public void Render_LeavesUnknownTokensAsLiteralText()
    {
        var template = new FileNameTemplate("{date}_{not_a_real_token}");
        string result = template.Render(Context());
        result.Should().Be("2026-05-01_{not_a_real_token}");
    }

    [Fact]
    public void Render_ResolvesAllSupportedTokensTogether()
    {
        var template = new FileNameTemplate(
            "{date:yyyyMMdd}_{time:HHmmss}_{mode}_{width}x{height}_{counter:000}_{user}");
        string result = template.Render(Context(counter: 42));
        result.Should().Be("20260501_143045_Region_1920x1080_042_alice");
    }

    [Fact]
    public void Constructor_RejectsBlankTemplate()
    {
        var act = () => new FileNameTemplate("   ");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void FromCapture_PullsTitleFromWindow()
    {
        var capture = new CaptureResult(
            new CaptureRegion(0, 0, 100, 100),
            100, 100,
            CapturePixelFormat.Bgra32,
            new byte[100 * 100 * 4],
            stride: 400,
            capturedAtUtc: DateTime.UtcNow,
            window: new WindowInfo("0x1", "Title", "explorer", new CaptureRegion(0, 0, 100, 100)));

        var ctx = FileNameContext.FromCapture(capture, counter: 9);

        ctx.WindowTitle.Should().Be("Title");
        ctx.ProcessName.Should().Be("explorer");
        ctx.Mode.Should().Be(CaptureMode.Window);
        ctx.Counter.Should().Be(9);
    }
}
