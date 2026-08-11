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
    string LifebloodSyringeToolId,
    int BeastEnhancementHealCap,
    bool BeastChargedAttackHealAtQuota)
{
    public static HealthBalanceOptions Defaults { get; } = new(
        Enabled: true,
        LifebloodSyringeToolId: "Lifeblood Syringe", // U/E3 候选，待 GetAllTools 探针升级
        BeastEnhancementHealCap: 0, // [待实测] 0=禁用配额追踪；BEA-003 待探针后启用
        BeastChargedAttackHealAtQuota: true); // BEA-003 蓄力攻击在配额到达时依然回 1 格

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(LifebloodSyringeToolId))
            errors.Add("Health.LifebloodSyringeToolId must not be empty");
        if (BeastEnhancementHealCap < 0) errors.Add("Health.BeastEnhancementHealCap must be >= 0");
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

/// <summary>
/// 共享亡怒系统数值（Rage 配置节）。纹章专用数值（如猎手 HUN-020~025）仍在各纹章节。
/// </summary>
public sealed record RageBalanceOptions(
    bool Enabled,
    double SuperRageDurationSeconds,
    int AttacksPerBonus,
    bool AutoSuperRageEnabled,
    bool ResetBonusOnDamage,
    double WandererDamageMultiplier,
    double WitchDashDamageMultiplier,
    double WitchSawbladeCritChance,
    string WitchSawbladeToolId,
    double ArchitectToolDamageMultiplier,
    double ShamanCritChance,
    int ShamanWaveSilkPerHit,
    double WandererSuperRageCritPerBonus,
    double ReaperExplosionDamageMultiplier,
    double ReaperExplosionRadius,
    int BeastSuperRageRepairCap,
    int WitchDashSilkPerHit,
    double WitchSuperRageBindDamageMultiplier,
    double WitchSuperRageBindRangeMultiplier,
    int ArchitectToolSilkPerHit)
{
    public static RageBalanceOptions Defaults { get; } = new(
        Enabled: true,
        SuperRageDurationSeconds: 10.0,
        AttacksPerBonus: 6,
        AutoSuperRageEnabled: true,
        ResetBonusOnDamage: false, // 0.32.0：受击不清空，时间归 0 才清空（HUN-024）
        WandererDamageMultiplier: 1.75, // WAN-020：普通亡怒针刺/近战伤害 ×1.75
        WitchDashDamageMultiplier: 1.0, // WIT-020：冲刺造成伤害，默认等于当前平A伤害 [待实测]
        WitchSawbladeCritChance: 0.1, // WIT-021：锯齿环（Brolly Spike）暴击率 10% [待实测]
        WitchSawbladeToolId: "Brolly Spike", // WIT-021：锯齿环工具 ID（E1：ToolCatalog/现有蓝工具接线均用此名）
        ArchitectToolDamageMultiplier: 1.75, // ARC-020 本阶段口径：所有工具伤害 ×1.75
        ShamanCritChance: 0.1, // SHA-021：剑气/蓄力斩暴击率 10%
        ShamanWaveSilkPerHit: 1, // SHA-020：剑气命中每击回复 1 丝
        WandererSuperRageCritPerBonus: 0.02, // WAN-021：超级亡怒每 6 次命中 +2% 暴击率
        ReaperExplosionDamageMultiplier: 1.0, // REA-024：暴击燃爆伤害 = 该次暴击最终伤害 × 倍率 [待实测]
        ReaperExplosionRadius: 3.0, // REA-024：暴击燃爆半径 [待实测，对齐建筑师电刑默认]
        BeastSuperRageRepairCap: 6, // BEA-023（xlsx）：碎面甲修复次数上限 6
        WitchDashSilkPerHit: 1, // WIT-024（xlsx）：超级亡怒冲刺每命中恢复 1 丝 [待实测]
        WitchSuperRageBindDamageMultiplier: 2.0, // WIT-025（xlsx）：超级亡怒缚丝回血技能伤害 ×2 [待实测]
        WitchSuperRageBindRangeMultiplier: 2.0, // WIT-025（xlsx）：超级亡怒缚丝回血技能范围 ×2 [待实测]
        ArchitectToolSilkPerHit: 1); // ARC-022（xlsx）：超级亡怒工具命中像平A一样回 1 丝 [待实测]

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (SuperRageDurationSeconds <= 0) errors.Add("Rage.SuperRageDurationSeconds must be > 0");
        if (AttacksPerBonus <= 0) errors.Add("Rage.AttacksPerBonus must be > 0");
        if (WandererDamageMultiplier <= 0) errors.Add("Rage.WandererDamageMultiplier must be > 0");
        if (WitchDashDamageMultiplier <= 0) errors.Add("Rage.WitchDashDamageMultiplier must be > 0");
        if (WitchSawbladeCritChance < 0 || WitchSawbladeCritChance > 1)
            errors.Add("Rage.WitchSawbladeCritChance must be in [0,1]");
        if (string.IsNullOrWhiteSpace(WitchSawbladeToolId))
            errors.Add("Rage.WitchSawbladeToolId must not be empty");
        if (ArchitectToolDamageMultiplier <= 0) errors.Add("Rage.ArchitectToolDamageMultiplier must be > 0");
        if (ShamanCritChance < 0 || ShamanCritChance > 1)
            errors.Add("Rage.ShamanCritChance must be in [0,1]");
        if (ShamanWaveSilkPerHit <= 0) errors.Add("Rage.ShamanWaveSilkPerHit must be > 0");
        if (WandererSuperRageCritPerBonus < 0 || WandererSuperRageCritPerBonus > 1)
            errors.Add("Rage.WandererSuperRageCritPerBonus must be in [0,1]");
        if (ReaperExplosionDamageMultiplier <= 0) errors.Add("Rage.ReaperExplosionDamageMultiplier must be > 0");
        if (ReaperExplosionRadius <= 0) errors.Add("Rage.ReaperExplosionRadius must be > 0");
        if (BeastSuperRageRepairCap <= 0) errors.Add("Rage.BeastSuperRageRepairCap must be > 0");
        if (WitchDashSilkPerHit <= 0) errors.Add("Rage.WitchDashSilkPerHit must be > 0");
        if (WitchSuperRageBindDamageMultiplier <= 0) errors.Add("Rage.WitchSuperRageBindDamageMultiplier must be > 0");
        if (WitchSuperRageBindRangeMultiplier <= 0) errors.Add("Rage.WitchSuperRageBindRangeMultiplier must be > 0");
        if (ArchitectToolSilkPerHit <= 0) errors.Add("Rage.ArchitectToolSilkPerHit must be > 0");
        return errors;
    }
}

public sealed record BalanceOptions(
    HunterBalanceOptions Hunter,
    SilkMotherBalanceOptions SilkMother,
    SafetyOptions Safety,
    HealthBalanceOptions Health,
    ToolBalanceOptions Tools,
    RageBalanceOptions Rage)
{
    public static BalanceOptions Defaults { get; } = new(
        HunterBalanceOptions.Defaults,
        SilkMotherBalanceOptions.Defaults,
        SafetyOptions.Defaults,
        HealthBalanceOptions.Defaults,
        ToolBalanceOptions.Defaults,
        RageBalanceOptions.Defaults);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        errors.AddRange(Hunter.Validate());
        errors.AddRange(SilkMother.Validate());
        errors.AddRange(Safety.Validate());
        errors.AddRange(Health.Validate());
        errors.AddRange(Tools.Validate());
        errors.AddRange(Rage.Validate());
        return errors;
    }
}
