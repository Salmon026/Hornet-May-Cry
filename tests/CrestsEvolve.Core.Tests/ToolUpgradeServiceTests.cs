using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ToolUpgradeServiceTests
{
    private static ToolUpgradeService CreateService(
        ToolUpgradeBalanceOptions? options = null,
        double safetyMaxDamageMultiplier = 50.0)
    {
        return new ToolUpgradeService(options ?? ToolUpgradeBalanceOptions.Defaults, safetyMaxDamageMultiplier);
    }

    [Fact]
    public void Defaults_AreValid()
    {
        Assert.Empty(ToolUpgradeBalanceOptions.Defaults.Validate());
    }

    [Fact]
    public void DisabledService_ReturnsIdentityModifiers()
    {
        var service = CreateService(ToolUpgradeBalanceOptions.Defaults with { Enabled = false });

        service.SetLevel("Sting Shard", 3);
        var modifiers = service.Resolve("Sting Shard", ToolColorKind.Red);

        Assert.Equal(0, modifiers.Level);
        Assert.Equal(1.0, modifiers.DamageMultiplier);
        Assert.Equal(1.0, modifiers.AmmoMultiplier);
        Assert.Equal(1.0, modifiers.CostMultiplier);
        Assert.Equal(1.0, modifiers.CooldownMultiplier);
    }

    [Fact]
    public void DisabledColor_ReturnsIdentityModifiers()
    {
        var options = ToolUpgradeBalanceOptions.Defaults with
        {
            Red = ToolColorUpgradeOptions.Defaults with { Enabled = false },
        };
        var service = CreateService(options);

        service.SetLevel("Sting Shard", 3);
        var modifiers = service.Resolve("Sting Shard", ToolColorKind.Red);

        Assert.Equal(0, modifiers.Level);
        Assert.Equal(1.0, modifiers.DamageMultiplier);
    }

    [Fact]
    public void Resolve_AppliesPerLevelMultipliers()
    {
        var service = CreateService();
        service.SetLevel("Sting Shard", 2);

        var modifiers = service.Resolve("Sting Shard", ToolColorKind.Red);

        Assert.Equal(2, modifiers.Level);
        Assert.Equal(1.21, modifiers.DamageMultiplier, 4);
        Assert.Equal(1.3225, modifiers.AmmoMultiplier, 4);
        Assert.Equal(0.9025, modifiers.CostMultiplier, 4);
        Assert.Equal(0.9025, modifiers.CooldownMultiplier, 4);
    }

    [Fact]
    public void Resolve_ClampsLevelToColorMax()
    {
        var options = ToolUpgradeBalanceOptions.Defaults with
        {
            Red = ToolColorUpgradeOptions.Defaults with { MaxLevel = 3 },
        };
        var service = CreateService(options);
        service.SetLevel("Sting Shard", 99);

        var modifiers = service.Resolve("Sting Shard", ToolColorKind.Red);

        Assert.Equal(3, modifiers.Level);
    }

    [Fact]
    public void SetLevel_Negative_Throws()
    {
        var service = CreateService();

        Assert.Throws<System.ArgumentOutOfRangeException>(() => service.SetLevel("Sting Shard", -1));
    }

    [Fact]
    public void SetLevel_UnknownTool_StoresLevel()
    {
        var service = CreateService();

        Assert.True(service.SetLevel("Modded Tool X", 1));
        Assert.Equal(1, service.GetLevel("Modded Tool X"));
    }

    [Fact]
    public void ResetLevels_ClearsAndReportsCount()
    {
        var service = CreateService();
        service.SetLevel("Sting Shard", 2);
        service.SetLevel("Flea Brew", 1);

        var count = service.ResetLevels(ResetReason.BenchRested);

        Assert.Equal(2, count);
        Assert.Equal(0, service.GetLevel("Sting Shard"));
        Assert.Equal(0, service.GetLevel("Flea Brew"));
        Assert.True(service.Revision >= 3);
    }

    [Fact]
    public void ApplyDamage_ScalesAndClamps()
    {
        var options = ToolUpgradeBalanceOptions.Defaults with
        {
            MaxDamageMultiplier = 1.5,
            Red = ToolColorUpgradeOptions.Defaults with { DamageMultiplierPerLevel = 1.5, MaxLevel = 10 },
        };
        var service = CreateService(options, safetyMaxDamageMultiplier: 50.0);
        service.SetLevel("Sting Shard", 10);
        var modifiers = service.Resolve("Sting Shard", ToolColorKind.Red);

        Assert.Equal(1.5, modifiers.DamageMultiplier, 4);
        Assert.Equal(12.0, ToolUpgradeService.ApplyDamage(8.0, modifiers), 4);
    }

    [Fact]
    public void ApplyCost_NeverDropsBelowOne_WhenBaseCostPositive()
    {
        var options = ToolUpgradeBalanceOptions.Defaults with
        {
            MinCostMultiplier = 0.5,
            Red = ToolColorUpgradeOptions.Defaults with { CostMultiplierPerLevel = 0.5, MaxLevel = 10 },
        };
        var service = CreateService(options);
        service.SetLevel("Sting Shard", 10);
        var modifiers = service.Resolve("Sting Shard", ToolColorKind.Red);

        Assert.Equal(0.5, modifiers.CostMultiplier, 4);
        Assert.Equal(1, ToolUpgradeService.ApplyCost(2, modifiers));
        Assert.Equal(0, ToolUpgradeService.ApplyCost(0, modifiers));
    }

    [Fact]
    public void ApplyAmmoCapacity_RoundsUpHalf()
    {
        var service = CreateService();
        service.SetLevel("Sting Shard", 1);
        var modifiers = service.Resolve("Sting Shard", ToolColorKind.Red);

        Assert.Equal(12, ToolUpgradeService.ApplyAmmoCapacity(10, modifiers));
    }

    [Fact]
    public void ApplyCooldown_ScalesDown()
    {
        var service = CreateService();
        service.SetLevel("Sting Shard", 1);
        var modifiers = service.Resolve("Sting Shard", ToolColorKind.Red);

        Assert.Equal(1.9, ToolUpgradeService.ApplyCooldown(2.0, modifiers), 4);
    }
}
