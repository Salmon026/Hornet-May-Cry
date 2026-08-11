using CrestsEvolve.Features.Tools.Blue;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class MossRulesTests
{
    [Theory]
    [InlineData(0, 1, 1)] // Mosscreep Tool 1 L1
    [InlineData(2, 1, 2)] // Mosscreep Tool 1 L2
    [InlineData(4, 1, 4)] // Mosscreep Tool 1 L3
    [InlineData(0, 2, 2)] // Mosscreep Tool 2 L1
    [InlineData(4, 2, 4)] // Mosscreep Tool 2 L2
    [InlineData(8, 2, 8)] // Mosscreep Tool 2 L3
    public void PerHitSpools_MatchesToolLevel(int configuredPerHit, int baseSilk, int expected)
    {
        Assert.Equal(expected, MossRules.PerHitSpools(configuredPerHit, baseSilk));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(0, 0)]
    public void WhiteDirectSilk_ClampsAtZero(int configuredWhite, int expected)
    {
        Assert.Equal(expected, MossRules.WhiteDirectSilk(configuredWhite));
    }
}
