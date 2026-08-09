using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class BalanceOptionsTests
{
    [Fact]
    public void Defaults_AreValid()
    {
        var options = BalanceOptions.Defaults;

        Assert.Empty(options.Validate());
        Assert.Empty(options.Hunter.Validate());
        Assert.Empty(options.SilkMother.Validate());
        Assert.Empty(options.Safety.Validate());
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void Hunter_InvalidDuration_Rejected(double duration)
    {
        var options = HunterBalanceOptions.Defaults with { StackDurationSeconds = duration };

        Assert.Contains(options.Validate(), e => e.Contains("StackDurationSeconds"));
    }

    [Theory]
    [InlineData(6, 6)]
    [InlineData(8, 6)]
    [InlineData(0, 6)]
    public void Hunter_InvalidThresholds_Rejected(int level2, int level3)
    {
        var options = HunterBalanceOptions.Defaults with { Level2Threshold = level2, Level3Threshold = level3 };

        Assert.Contains(options.Validate(), e => e.Contains("Level3Threshold") || e.Contains("Level2Threshold"));
    }

    [Fact]
    public void Hunter_Level3AboveMaxStacks_Rejected()
    {
        var options = HunterBalanceOptions.Defaults with { Level3Threshold = 13 };

        Assert.Contains(options.Validate(), e => e.Contains("<= 12"));
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData(-0.1)]
    public void Hunter_InvalidCritChance_Rejected(double chance)
    {
        var options = HunterBalanceOptions.Defaults with { DiceCritChanceL1 = chance };

        Assert.Contains(options.Validate(), e => e.Contains("DiceCritChanceL1"));
    }

    [Fact]
    public void Hunter_NegativeCharmOffset_Rejected()
    {
        var options = HunterBalanceOptions.Defaults with { Level2CharmOffset = -1 };

        Assert.Contains(options.Validate(), e => e.Contains("Level2CharmOffset"));
    }

    [Fact]
    public void SilkMother_InvalidStageRange_Rejected()
    {
        var options = SilkMotherBalanceOptions.Defaults with { MaxStage = 0 };

        Assert.Contains(options.Validate(), e => e.Contains("MaxStage"));
    }

    [Fact]
    public void SilkMother_CapBelowMinimum_Rejected()
    {
        var options = SilkMotherBalanceOptions.Defaults with { SilkCapWhileEnhanced = 5 };

        Assert.Contains(options.Validate(), e => e.Contains("SilkCapWhileEnhanced"));
    }

    [Fact]
    public void Safety_InvalidValues_Rejected()
    {
        Assert.Contains((SafetyOptions.Defaults with { MaxCriticalChance = 0 }).Validate(), e => e.Contains("MaxCriticalChance"));
        Assert.Contains((SafetyOptions.Defaults with { MaxDamageMultiplier = 0 }).Validate(), e => e.Contains("MaxDamageMultiplier"));
        Assert.Contains((SafetyOptions.Defaults with { MaxInvulnerabilityLeaseSeconds = 0 }).Validate(), e => e.Contains("MaxInvulnerabilityLeaseSeconds"));
    }

    [Fact]
    public void Root_AggregatesSubErrors()
    {
        var options = new BalanceOptions(
            HunterBalanceOptions.Defaults with { StackDurationSeconds = 0 },
            SilkMotherBalanceOptions.Defaults with { MaxStage = 0 },
            SafetyOptions.Defaults,
            HealthBalanceOptions.Defaults,
            ToolBalanceOptions.Defaults);

        var errors = options.Validate();

        Assert.Contains(errors, e => e.Contains("StackDurationSeconds"));
        Assert.Contains(errors, e => e.Contains("MaxStage"));
    }

    [Fact]
    public void Health_InvalidValues_Rejected()
    {
        Assert.Contains(
            (HealthBalanceOptions.Defaults with { RedMarkedCap = 0 }).Validate(),
            e => e.Contains("RedMarkedCap"));
        Assert.Contains(
            (HealthBalanceOptions.Defaults with { ShardConversionUnit = 0 }).Validate(),
            e => e.Contains("ShardConversionUnit"));
    }

    [Fact]
    public void Tools_InvalidValues_Rejected()
    {
        Assert.Contains(
            (ToolBalanceOptions.Defaults with { MagazineCapacity = 0 }).Validate(),
            e => e.Contains("MagazineCapacity"));
        Assert.Contains(
            (ToolBalanceOptions.Defaults with
            {
                Upgrades = ToolUpgradeBalanceOptions.Defaults with
                {
                    Red = ToolColorUpgradeOptions.Defaults with { DamageMultiplierPerLevel = 0.9 },
                },
            }).Validate(),
            e => e.Contains("DamageMultiplierPerLevel"));
    }

    [Fact]
    public void Root_AggregatesHealthAndToolsErrors()
    {
        var options = new BalanceOptions(
            HunterBalanceOptions.Defaults,
            SilkMotherBalanceOptions.Defaults,
            SafetyOptions.Defaults,
            HealthBalanceOptions.Defaults with { BlueMarkedCap = 0 },
            ToolBalanceOptions.Defaults with { ToolReplenishTarget = -1 });

        var errors = options.Validate();

        Assert.Contains(errors, e => e.Contains("BlueMarkedCap"));
        Assert.Contains(errors, e => e.Contains("ToolReplenishTarget"));
    }
}
