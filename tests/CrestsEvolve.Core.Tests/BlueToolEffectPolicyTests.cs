using CrestsEvolve.GameInterop.Patches;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class BlueToolEffectPolicyTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void EffectDamagePrefix_OnlyForFallbackHits(bool hasRepresentingTool, bool expected)
    {
        Assert.Equal(expected, BlueToolEffectPatches.ShouldApplyEffectDamagePrefix(hasRepresentingTool));
    }

    [Theory]
    [InlineData("Cogwork Flier", true)]
    [InlineData("Cogfly", true)]
    [InlineData("Longneedle", false)]
    public void CogworkStorageTool_MatchesKnownNames(string toolName, bool expected)
    {
        Assert.Equal(expected, BlueToolEffectPatches.IsCogworkStorageTool(toolName));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void ShellSatchelWhiteFixedCost_GatesOnWhiteSlotAndEffect(
        bool inWhiteSlot,
        bool effectEnabled,
        bool expected)
    {
        Assert.Equal(
            expected,
            BlueToolEffectPatches.ShouldApplyShellSatchelWhiteFixedCost(inWhiteSlot, effectEnabled));
    }

    [Theory]
    [InlineData(true, 2, "Cogwork Flier", true)]
    [InlineData(true, 3, "Cogfly", true)]
    [InlineData(true, 1, "Cogwork Flier", false)]
    [InlineData(true, 2, "Longneedle", false)]
    [InlineData(false, 3, "Cogfly", false)]
    public void ShellSatchelAbsoluteStorage_GatesOnEquipLevelAndTool(
        bool equipped,
        int level,
        string toolName,
        bool expected)
    {
        Assert.Equal(
            expected,
            BlueToolEffectPatches.ShouldApplyShellSatchelAbsoluteStorage(equipped, level, toolName));
    }

    [Theory]
    [InlineData(true, 2, true, true)]
    [InlineData(true, 3, true, true)]
    [InlineData(true, 2, false, false)]
    [InlineData(true, 1, true, false)]
    [InlineData(false, 3, true, false)]
    public void ForceDiceLucky_RequiresEquippedLevelAndCritWindow(
        bool equipped,
        int level,
        bool inWindow,
        bool expected)
    {
        Assert.Equal(expected, BlueToolEffectPatches.ShouldForceDiceLucky(equipped, level, inWindow));
    }

    [Theory]
    [InlineData("Bell Bind", null, true)]
    [InlineData(null, "SomeBellHit", true)]
    [InlineData(null, "ShieldFx", true)]
    [InlineData(null, "NailSlash", false)]
    [InlineData("Brolly Spike", null, false)]
    public void BellBindSource_MatchesToolOrSourceName(
        string? toolName,
        string? sourceName,
        bool expected)
    {
        Assert.Equal(expected, BlueToolEffectPatches.IsBellBindSource(toolName, sourceName));
    }

    [Fact]
    public void GetDamageMultiplier_ThiefClaw_NoLongerReturnsClawlineMultiplier()
    {
        // C2：ClawlineDamageMultiplier（2/4）不再走通用路径，基础路径恢复 ×1。
        Assert.Equal(1.0, BlueToolEffectPatches.GetDamageMultiplier("Thief Claw"));
    }
}
