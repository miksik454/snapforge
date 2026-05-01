using FluentAssertions;
using SnapForge.Core.Capture;

namespace SnapForge.Core.Tests.Capture;

public class CaptureRegionTests
{
    [Fact]
    public void FromPoints_NormalizesOrder()
    {
        var region = CaptureRegion.FromPoints(100, 200, 30, 40);

        region.X.Should().Be(30);
        region.Y.Should().Be(40);
        region.Width.Should().Be(70);
        region.Height.Should().Be(160);
    }

    [Fact]
    public void FromPoints_HandlesIdenticalPoints()
    {
        var region = CaptureRegion.FromPoints(50, 50, 50, 50);

        region.IsEmpty.Should().BeTrue();
        region.Width.Should().Be(0);
        region.Height.Should().Be(0);
    }

    [Fact]
    public void RightAndBottom_AreCornerInclusive()
    {
        var region = new CaptureRegion(10, 20, 30, 40);

        region.Right.Should().Be(40);
        region.Bottom.Should().Be(60);
    }

    [Fact]
    public void Contains_ReturnsExpected()
    {
        var region = new CaptureRegion(0, 0, 10, 10);

        region.Contains(0, 0).Should().BeTrue();
        region.Contains(9, 9).Should().BeTrue();
        region.Contains(10, 5).Should().BeFalse();
        region.Contains(-1, 5).Should().BeFalse();
    }

    [Fact]
    public void ClampTo_ShrinksToBounds()
    {
        var region = new CaptureRegion(-10, -10, 100, 100);
        var bounds = new CaptureRegion(0, 0, 50, 50);

        var clamped = region.ClampTo(bounds);

        clamped.Should().Be(new CaptureRegion(0, 0, 50, 50));
    }

    [Fact]
    public void ClampTo_ProducesEmptyWhenDisjoint()
    {
        var region = new CaptureRegion(100, 100, 10, 10);
        var bounds = new CaptureRegion(0, 0, 50, 50);

        var clamped = region.ClampTo(bounds);

        clamped.IsEmpty.Should().BeTrue();
    }

    [Fact]
    public void Inflate_ExpandsAllSides()
    {
        var region = new CaptureRegion(10, 10, 20, 20);
        var inflated = region.Inflate(5);

        inflated.Should().Be(new CaptureRegion(5, 5, 30, 30));
    }
}
