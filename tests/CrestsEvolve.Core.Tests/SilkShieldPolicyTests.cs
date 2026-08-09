using CrestsEvolve.Core.Combat;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class SilkShieldPolicyTests
{
    [Fact]
    public void Resolve_ZeroSilk_PassesAllDamage()
    {
        var policy = new SilkShieldPolicy();

        var result = policy.Resolve(incomingMaskDamage: 2, currentSilk: 0);

        Assert.Equal(0, result.AbsorbedMaskDamage);
        Assert.Equal(0, result.SilkSpent);
        Assert.Equal(2, result.RemainingMaskDamage);
        Assert.True(result.ShouldExitEnhancement);
    }

    [Fact]
    public void Resolve_PartialAbsorb_UsesWholeUnitsOnly()
    {
        var policy = new SilkShieldPolicy();

        var result = policy.Resolve(incomingMaskDamage: 2, currentSilk: 5, silkPerMask: 3);

        Assert.Equal(1, result.AbsorbedMaskDamage);
        Assert.Equal(3, result.SilkSpent);
        Assert.Equal(1, result.RemainingMaskDamage);
        Assert.True(result.ShouldExitEnhancement);
    }

    [Fact]
    public void Resolve_FullAbsorb_DoesNotExitEnhancement()
    {
        var policy = new SilkShieldPolicy();

        var result = policy.Resolve(incomingMaskDamage: 1, currentSilk: 3, silkPerMask: 3);

        Assert.Equal(1, result.AbsorbedMaskDamage);
        Assert.Equal(3, result.SilkSpent);
        Assert.Equal(0, result.RemainingMaskDamage);
        Assert.False(result.ShouldExitEnhancement);
    }

    [Fact]
    public void Resolve_TwoMaskDamage_FullyAbsorbedWithSixSilk()
    {
        var policy = new SilkShieldPolicy();

        var result = policy.Resolve(incomingMaskDamage: 2, currentSilk: 6, silkPerMask: 3);

        Assert.Equal(2, result.AbsorbedMaskDamage);
        Assert.Equal(6, result.SilkSpent);
        Assert.Equal(0, result.RemainingMaskDamage);
        Assert.False(result.ShouldExitEnhancement);
    }

    [Fact]
    public void Resolve_InvalidInputs_Throw()
    {
        var policy = new SilkShieldPolicy();

        Assert.Throws<ArgumentOutOfRangeException>(() => policy.Resolve(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => policy.Resolve(1, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => policy.Resolve(1, 0, 0));
    }
}
