using TomFoolery.Core;
using Xunit;

namespace TomFoolery.Tests;

public class HoldTests
{
    private static readonly TimeSpan Base = TimeSpan.FromMilliseconds(300);

    [Fact]
    public void NoJitterReturnsBase() =>
        Assert.Equal(Base, Hold.Jittered(Base, 0f, new Random(1)));

    [Fact]
    public void StaysWithinJitterBand()
    {
        var rng = new Random(7);
        for (var i = 0; i < 1000; i++)
            Assert.InRange(Hold.Jittered(Base, 0.4f, rng).TotalMilliseconds, 180, 420);
    }

    [Fact]
    public void ActuallyVaries()
    {
        var rng = new Random(7);
        var values = Enumerable.Range(0, 50).Select(_ => Hold.Jittered(Base, 0.4f, rng)).Distinct();
        Assert.True(values.Count() > 10);
    }

    [Fact]
    public void NeverBelowMinimum()
    {
        var rng = new Random(3);
        for (var i = 0; i < 1000; i++)
            Assert.True(Hold.Jittered(Hold.Minimum, 1f, rng) >= Hold.Minimum);
    }
}
