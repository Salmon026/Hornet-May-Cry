using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class MultibindValuesResolverTests
{
    [Fact]
    public void LevelZero_ReturnsVanillaValues()
    {
        var v = MultibindValuesResolver.Resolve(0, false);
        Assert.Equal(2, v.SegmentCount);
        Assert.Equal(2, v.HealPerSegment);
        Assert.Equal(0.8f, v.SegmentSeconds, 4);
        Assert.Equal(4, v.BeastWitchHealCap);
    }

    [Fact]
    public void LevelTwo_ReturnsThreeSegments()
    {
        var v = MultibindValuesResolver.Resolve(2, false);
        Assert.Equal(3, v.SegmentCount);
        Assert.Equal(2, v.HealPerSegment);
        Assert.Equal(0.6f, v.SegmentSeconds, 4);
        Assert.Equal(6, v.BeastWitchHealCap);
    }

    [Fact]
    public void LevelThree_ReturnsFourSegments()
    {
        var v = MultibindValuesResolver.Resolve(3, false);
        Assert.Equal(4, v.SegmentCount);
        Assert.Equal(2, v.HealPerSegment);
        Assert.Equal(0.5f, v.SegmentSeconds, 4);
        Assert.Equal(8, v.BeastWitchHealCap);
    }

    [Fact]
    public void WhiteSlot_HealsThreePerSegment()
    {
        var v = MultibindValuesResolver.Resolve(1, true);
        Assert.Equal(2, v.SegmentCount);
        Assert.Equal(3, v.HealPerSegment);
        Assert.Equal(0.8f, v.SegmentSeconds, 4);
        Assert.Equal(4, v.BeastWitchHealCap);
    }

    [Fact]
    public void WhiteSlotAtLevelThree_HealsTwelveTotal()
    {
        var v = MultibindValuesResolver.Resolve(3, true);
        Assert.Equal(4, v.SegmentCount);
        Assert.Equal(3, v.HealPerSegment);
        Assert.Equal(0.5f, v.SegmentSeconds, 4);
        Assert.Equal(8, v.BeastWitchHealCap);
    }
}
