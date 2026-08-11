using CrestsEvolve.Features.Tools.Blue;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class RevengeCrystalRulesTests
{
    [Theory]
    [InlineData(true, false, 2, 2, true)]
    [InlineData(true, false, 3, 3, true)]
    [InlineData(false, false, 2, 2, false)] // not equipped
    [InlineData(true, true, 2, 2, true)] // white slot also gets damage extras
    [InlineData(true, true, 3, 3, true)]
    [InlineData(true, false, 1, 2, false)] // level 1
    [InlineData(true, false, 2, 1, false)] // configured count not reached
    public void ShouldSpawnExtras_Gate(bool equipped, bool inWhiteSlot, int level, int count, bool expected)
    {
        Assert.Equal(expected, RevengeCrystalRules.ShouldSpawnExtras(equipped, inWhiteSlot, level, count));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    public void ExtraCount_Matches(int configuredCount, int expected)
    {
        Assert.Equal(expected, RevengeCrystalRules.ExtraCount(configuredCount));
    }
}
