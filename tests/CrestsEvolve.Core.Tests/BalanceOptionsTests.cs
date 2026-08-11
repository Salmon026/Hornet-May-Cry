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
            ToolBalanceOptions.Defaults,
            RageBalanceOptions.Defaults);

        var errors = options.Validate();

        Assert.Contains(errors, e => e.Contains("StackDurationSeconds"));
        Assert.Contains(errors, e => e.Contains("MaxStage"));
    }

    [Fact]
    public void Health_InvalidValues_Rejected()
    {
        Assert.Contains(
            (HealthBalanceOptions.Defaults with { LifebloodSyringeToolId = "" }).Validate(),
            e => e.Contains("LifebloodSyringeToolId"));
        Assert.Contains(
            (HealthBalanceOptions.Defaults with { BeastEnhancementHealCap = -1 }).Validate(),
            e => e.Contains("BeastEnhancementHealCap"));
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
            HealthBalanceOptions.Defaults with { BeastEnhancementHealCap = -1 },
            ToolBalanceOptions.Defaults with { ToolReplenishTarget = -1 },
            RageBalanceOptions.Defaults);

        var errors = options.Validate();

        Assert.Contains(errors, e => e.Contains("BeastEnhancementHealCap"));
        Assert.Contains(errors, e => e.Contains("ToolReplenishTarget"));
    }

    [Fact]
    public void Rage_InvalidValues_Rejected()
    {
        Assert.Contains(
            (RageBalanceOptions.Defaults with { SuperRageDurationSeconds = 0 }).Validate(),
            e => e.Contains("SuperRageDurationSeconds"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { AttacksPerBonus = 0 }).Validate(),
            e => e.Contains("AttacksPerBonus"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { WandererDamageMultiplier = 0 }).Validate(),
            e => e.Contains("WandererDamageMultiplier"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { WitchDashDamageMultiplier = 0 }).Validate(),
            e => e.Contains("WitchDashDamageMultiplier"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { WitchSawbladeCritChance = 1.1 }).Validate(),
            e => e.Contains("WitchSawbladeCritChance"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { WitchSawbladeToolId = "" }).Validate(),
            e => e.Contains("WitchSawbladeToolId"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { ArchitectToolDamageMultiplier = 0 }).Validate(),
            e => e.Contains("ArchitectToolDamageMultiplier"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { ShamanCritChance = -0.1 }).Validate(),
            e => e.Contains("ShamanCritChance"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { ShamanWaveSilkPerHit = 0 }).Validate(),
            e => e.Contains("ShamanWaveSilkPerHit"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { WandererSuperRageCritPerBonus = 1.1 }).Validate(),
            e => e.Contains("WandererSuperRageCritPerBonus"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { ReaperExplosionDamageMultiplier = 0 }).Validate(),
            e => e.Contains("ReaperExplosionDamageMultiplier"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { ReaperExplosionRadius = 0 }).Validate(),
            e => e.Contains("ReaperExplosionRadius"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { BeastSuperRageRepairCap = 0 }).Validate(),
            e => e.Contains("BeastSuperRageRepairCap"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { WitchDashSilkPerHit = 0 }).Validate(),
            e => e.Contains("WitchDashSilkPerHit"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { WitchSuperRageBindDamageMultiplier = 0 }).Validate(),
            e => e.Contains("WitchSuperRageBindDamageMultiplier"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { WitchSuperRageBindRangeMultiplier = 0 }).Validate(),
            e => e.Contains("WitchSuperRageBindRangeMultiplier"));
        Assert.Contains(
            (RageBalanceOptions.Defaults with { ArchitectToolSilkPerHit = 0 }).Validate(),
            e => e.Contains("ArchitectToolSilkPerHit"));
    }
}
