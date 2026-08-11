using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class QuickSlingWhiteSlotRulesTests
{
    [Theory]
    [InlineData("Flintstone", true)]
    [InlineData("Flea Brew", true)]
    [InlineData("Lifeblood Syringe", true)]
    [InlineData("Straight Pin", false)]
    [InlineData("Silkshot", false)]
    public void IsWhiteSlotModifiedTool_MatchesThreeRedTools(string toolName, bool expected)
    {
        Assert.Equal(expected, QuickSlingWhiteSlotRules.IsWhiteSlotModifiedTool(toolName));
    }

    [Theory]
    [InlineData(0, 2.0)]
    [InlineData(2, 2.0)]
    [InlineData(3, 3.0)]
    [InlineData(4, 4.0)]
    public void DurationMultiplier_UsesExplicitDataOrFallback(int throwCount, double expected)
    {
        var fx = new ToolEffectSpec(QuickSlingThrowCount: throwCount);
        Assert.Equal(expected, QuickSlingWhiteSlotRules.DurationMultiplier(fx), 4);
    }

    [Fact]
    public void DurationMultiplier_PrefersExplicitMultiplier()
    {
        var fx = new ToolEffectSpec(
            QuickSlingThrowCount: 4,
            QuickSlingDurationMultiplier: 2.5);
        Assert.Equal(2.5, QuickSlingWhiteSlotRules.DurationMultiplier(fx), 4);
    }

    [Fact]
    public void SyringeBlueHealth_MatchesRerollCoefficient()
    {
        Assert.Equal(2, QuickSlingWhiteSlotRules.SyringeBlueHealth(new ToolEffectSpec()));
        Assert.Equal(
            3,
            QuickSlingWhiteSlotRules.SyringeBlueHealth(
                new ToolEffectSpec(
                    QuickSlingWhiteSlotModifier: true,
                    QuickSlingDurationMultiplier: 3,
                    QuickSlingSyringeBlueHealth: 3)));
        Assert.Equal(
            4,
            QuickSlingWhiteSlotRules.SyringeBlueHealth(
                new ToolEffectSpec(
                    QuickSlingWhiteSlotModifier: true,
                    QuickSlingDurationMultiplier: 4,
                    QuickSlingSyringeBlueHealth: 4)));
        Assert.Equal(
            2,
            QuickSlingWhiteSlotRules.SyringeBlueHealth(
                new ToolEffectSpec(QuickSlingWhiteSlotModifier: true, QuickSlingDurationMultiplier: 2)));
    }

    [Theory]
    [InlineData(true, true, "Flintstone", true)]
    [InlineData(true, true, "Straight Pin", false)]
    [InlineData(false, true, "Flintstone", false)]
    [InlineData(true, false, "Flea Brew", false)]
    [InlineData(false, false, "Lifeblood Syringe", false)]
    public void ShouldApplyWhiteSlotModifier_RequiresWhiteSlotAndModifierFlag(
        bool whiteModifier,
        bool inWhiteSlot,
        string toolName,
        bool expected)
    {
        var fx = new ToolEffectSpec(QuickSlingWhiteSlotModifier: whiteModifier);
        Assert.Equal(
            expected,
            QuickSlingWhiteSlotRules.ShouldApplyWhiteSlotModifier(fx, inWhiteSlot, toolName));
    }

    [Theory]
    [InlineData(false, 3, true)]
    [InlineData(false, 4, true)]
    [InlineData(false, 2, false)]
    [InlineData(true, 4, false)]
    [InlineData(true, 3, false)]
    public void ShouldStartThrowChain_OnlyForNonModifiedToolsAtLevel2Plus(
        bool isWhiteSlotModifiedTool,
        int throwCount,
        bool expected)
    {
        Assert.Equal(
            expected,
            QuickSlingWhiteSlotRules.ShouldStartThrowChain(isWhiteSlotModifiedTool, throwCount));
    }
}
