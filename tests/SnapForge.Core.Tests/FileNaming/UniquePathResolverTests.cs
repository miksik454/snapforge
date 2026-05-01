using FluentAssertions;
using SnapForge.Core.FileNaming;

namespace SnapForge.Core.Tests.FileNaming;

public class UniquePathResolverTests
{
    [Fact]
    public void Resolve_ReturnsInputWhenFileDoesNotExist()
    {
        string result = UniquePathResolver.Resolve("/tmp/foo.png", _ => false);
        result.Should().Be("/tmp/foo.png");
    }

    [Fact]
    public void Resolve_AppendsParenthesizedSuffix_OnFirstCollision()
    {
        var existing = new HashSet<string> { "/tmp/foo.png" };
        string result = UniquePathResolver.Resolve("/tmp/foo.png", existing.Contains);
        result.Should().Be("/tmp/foo (2).png");
    }

    [Fact]
    public void Resolve_KeepsIncrementingUntilFree()
    {
        var existing = new HashSet<string>
        {
            "/tmp/foo.png", "/tmp/foo (2).png", "/tmp/foo (3).png", "/tmp/foo (4).png",
        };
        string result = UniquePathResolver.Resolve("/tmp/foo.png", existing.Contains);
        result.Should().Be("/tmp/foo (5).png");
    }

    [Fact]
    public void Resolve_HandlesPathsWithoutDirectory()
    {
        var existing = new HashSet<string> { "foo.png" };
        string result = UniquePathResolver.Resolve("foo.png", existing.Contains);
        result.Should().Be("foo (2).png");
    }

    [Fact]
    public void Resolve_HonorsMaxAttempts()
    {
        var act = () => UniquePathResolver.Resolve("/tmp/foo.png", _ => true, maxAttempts: 3);
        act.Should().Throw<InvalidOperationException>();
    }
}
