using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class QuickbindValuesResolverTests
{
    [Fact]
    public void LevelZero_ReturnsVanillaFactor()
    {
        Assert.Equal(0.6, QuickbindValuesResolver.Resolve(0, false).DurationFactor, 4);
    }

    [Fact]
    public void LevelTwo_ReturnsTwentyPercent()
    {
        Assert.Equal(0.2, QuickbindValuesResolver.Resolve(2, false).DurationFactor, 4);
    }

    [Fact]
    public void LevelThree_ClampsToTenPercent()
    {
        Assert.Equal(0.1, QuickbindValuesResolver.Resolve(3, false).DurationFactor, 4);
    }

    [Fact]
    public void WhiteSlot_AppliesExtraFortyPercent()
    {
        Assert.Equal(0.36, QuickbindValuesResolver.Resolve(1, true).DurationFactor, 4);
    }

    [Fact]
    public void WhiteSlotAtLevelThree_ClampsToMinimum()
    {
        Assert.Equal(0.06, QuickbindValuesResolver.Resolve(3, true).DurationFactor, 4);
    }
}
