using System;
using System.Collections.Generic;
using CrestsEvolve.Core.Tools;

namespace CrestsEvolve.Core.Balance;

/// <summary>
/// 数值中心：纹章数值的唯一纯数据源（设计参考 CrestOptimizer，MIT，DanielStegink 2025）。
/// 默认值 = docs/03 文档值；标注 [待实测] 的为保守默认，待用户游戏内确认。
/// </summary>
public sealed record HunterBalanceOptions(
    bool Enabled,
    double StackDurationSeconds,
    int Level2Threshold,
    int Level3Threshold,
    int Level2CharmOffset,
    int Level3CharmOffset,
    int RageMinStacks,
    int SuperRageHitsPerBonus,
    double SuperRageFlatDamagePerBonus,
    double SuperRageDurationSeconds,
    double DashAttackRangeMultiplier,
    bool DashAttackPierce,
    double DashInvulnerabilitySeconds,
    double DiceCritChanceL1,
    double DiceCritChanceL2,
    double DiceCritChanceL3,
    double EnhancedDiceCritBonusL1,
    double EnhancedDiceCritBonusL2)
{
    public static HunterBalanceOptions Defaults { get; } = new(
        Enabled: true,
        StackDurationSeconds: 10.0,
        Level2Threshold: 6,
        Level3Threshold: 12,
        Level2CharmOffset: 1,
        Level3CharmOffset: 2,
        RageMinStacks: 6,
        SuperRageHitsPerBonus: 6,
        SuperRageFlatDamagePerBonus: 5.0,
        SuperRageDurationSeconds: 10.0,
        DashAttackRangeMultiplier: 1.0, // [待实测]
        DashAttackPierce: true, // [待实测]
        DashInvulnerabilitySeconds: 0.1, // [待实测]
        DiceCritChanceL1: 0.03,
        DiceCritChanceL2: 0.05,
        DiceCritChanceL3: 0.07,
        EnhancedDiceCritBonusL1: 0.01, // [待实测]
        EnhancedDiceCritBonusL2: 0.02); // [待实测]

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (StackDurationSeconds <= 0) errors.Add("Hunter.StackDurationSeconds must be > 0");
        if (Level2Threshold <= 0) errors.Add("Hunter.Level2Threshold must be > 0");
        if (Level3Threshold <= Level2Threshold) errors.Add("Hunter.Level3Threshold must be > Level2Threshold");
        if (Level3Threshold > 12) errors.Add("Hunter.Level3Threshold must be <= 12");
        if (Level2CharmOffset < 0) errors.Add("Hunter.Level2CharmOffset must be >= 0");
        if (Level3CharmOffset < 0) errors.Add("Hunter.Level3CharmOffset must be >= 0");
        if (RageMinStacks <= 0) errors.Add("Hunter.RageMinStacks must be > 0");
        if (SuperRageHitsPerBonus <= 0) errors.Add("Hunter.SuperRageHitsPerBonus must be > 0");
        if (SuperRageFlatDamagePerBonus < 0) errors.Add("Hunter.SuperRageFlatDamagePerBonus must be >= 0");
        if (SuperRageDurationSeconds <= 0) errors.Add("Hunter.SuperRageDurationSeconds must be > 0");
        if (DashAttackRangeMultiplier <= 0) errors.Add("Hunter.DashAttackRangeMultiplier must be > 0");
        if (DashInvulnerabilitySeconds < 0) errors.Add("Hunter.DashInvulnerabilitySeconds must be >= 0");
        if (DiceCritChanceL1 is < 0 or > 1) errors.Add("Hunter.DiceCritChanceL1 must be in [0,1]");
        if (DiceCritChanceL2 is < 0 or > 1) errors.Add("Hunter.DiceCritChanceL2 must be in [0,1]");
        if (DiceCritChanceL3 is < 0 or > 1) errors.Add("Hunter.DiceCritChanceL3 must be in [0,1]");
        if (EnhancedDiceCritBonusL1 < 0) errors.Add("Hunter.EnhancedDiceCritBonusL1 must be >= 0");
        if (EnhancedDiceCritBonusL2 < 0) errors.Add("Hunter.EnhancedDiceCritBonusL2 must be >= 0");
        return errors;
    }
}

public sealed record SilkMotherBalanceOptions(
    bool Enabled,
    int MaxStage,
    int StageCostSilk,
    int SilkPerMaskDamage,
    int SilkCapWhileEnhanced,
    int MinimumSilkToEnter)
{
    public static SilkMotherBalanceOptions Defaults { get; } = new(
        Enabled: true,
        MaxStage: 12,
        StageCostSilk: 9,
        SilkPerMaskDamage: 3,
        SilkCapWhileEnhanced: 99,
        MinimumSilkToEnter: 9);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (MaxStage is < 1 or > 99) errors.Add("SilkMother.MaxStage must be in [1,99]");
        if (StageCostSilk <= 0) errors.Add("SilkMother.StageCostSilk must be > 0");
        if (SilkPerMaskDamage <= 0) errors.Add("SilkMother.SilkPerMaskDamage must be > 0");
        if (MinimumSilkToEnter <= 0) errors.Add("SilkMother.MinimumSilkToEnter must be > 0");
        if (SilkCapWhileEnhanced < MinimumSilkToEnter)
            errors.Add("SilkMother.SilkCapWhileEnhanced must be >= MinimumSilkToEnter");
        return errors;
    }
}

public sealed record SafetyOptions(
    double MaxCriticalChance,
    double MaxDamageMultiplier,
    int MaxAdditionalDamageDepth,
    double MaxInvulnerabilityLeaseSeconds)
{
    public static SafetyOptions Defaults { get; } = new(
        MaxCriticalChance: 1.0,
        MaxDamageMultiplier: 50.0,
        MaxAdditionalDamageDepth: 1,
        MaxInvulnerabilityLeaseSeconds: 10.0);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (MaxCriticalChance is <= 0 or > 1) errors.Add("Safety.MaxCriticalChance must be in (0,1]");
        if (MaxDamageMultiplier < 1) errors.Add("Safety.MaxDamageMultiplier must be >= 1");
        if (MaxAdditionalDamageDepth < 0) errors.Add("Safety.MaxAdditionalDamageDepth must be >= 0");
        if (MaxInvulnerabilityLeaseSeconds <= 0) errors.Add("Safety.MaxInvulnerabilityLeaseSeconds must be > 0");
        return errors;
    }
}

public sealed record HealthBalanceOptions(
    bool Enabled,
    int RedMarkedCap,
    int GreenMarkedCap,
    int PurpleMarkedCap,
    int BlueMarkedCap,
    int ShardRepairCapacity,
    int ShardConversionUnit)
{
    public static HealthBalanceOptions Defaults { get; } = new(
        Enabled: true,
        RedMarkedCap: 9,
        GreenMarkedCap: 9,
        PurpleMarkedCap: 8, // ARC-049 紫血上限
        BlueMarkedCap: 99, // WIT-025 蓝血上限
        ShardRepairCapacity: 9, // BEA-023 碎面甲恢复上限
        ShardConversionUnit: 3); // 3 点治疗 = 1 次碎面甲恢复

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (RedMarkedCap <= 0) errors.Add("Health.RedMarkedCap must be > 0");
        if (GreenMarkedCap <= 0) errors.Add("Health.GreenMarkedCap must be > 0");
        if (PurpleMarkedCap <= 0) errors.Add("Health.PurpleMarkedCap must be > 0");
        if (BlueMarkedCap <= 0) errors.Add("Health.BlueMarkedCap must be > 0");
        if (ShardRepairCapacity < 0) errors.Add("Health.ShardRepairCapacity must be >= 0");
        if (ShardConversionUnit <= 0) errors.Add("Health.ShardConversionUnit must be > 0");
        return errors;
    }
}

public sealed record ToolBalanceOptions(
    bool Enabled,
    int MagazineCapacity,
    int ToolReplenishTarget,
    ToolUpgradeBalanceOptions Upgrades)
{
    public static ToolBalanceOptions Defaults { get; } = new(
        Enabled: true,
        MagazineCapacity: 80, // ARC-034 弹夹固定 80 发
        ToolReplenishTarget: 1,
        Upgrades: ToolUpgradeBalanceOptions.Defaults);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (MagazineCapacity <= 0) errors.Add("Tools.MagazineCapacity must be > 0");
        if (ToolReplenishTarget < 0) errors.Add("Tools.ToolReplenishTarget must be >= 0");
        errors.AddRange(Upgrades.Validate());
        return errors;
    }
}

public sealed record BalanceOptions(
    HunterBalanceOptions Hunter,
    SilkMotherBalanceOptions SilkMother,
    SafetyOptions Safety,
    HealthBalanceOptions Health,
    ToolBalanceOptions Tools)
{
    public static BalanceOptions Defaults { get; } = new(
        HunterBalanceOptions.Defaults,
        SilkMotherBalanceOptions.Defaults,
        SafetyOptions.Defaults,
        HealthBalanceOptions.Defaults,
        ToolBalanceOptions.Defaults);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        errors.AddRange(Hunter.Validate());
        errors.AddRange(SilkMother.Validate());
        errors.AddRange(Safety.Validate());
        errors.AddRange(Health.Validate());
        errors.AddRange(Tools.Validate());
        return errors;
    }
}
