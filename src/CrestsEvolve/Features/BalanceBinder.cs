using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Tools;

namespace CrestsEvolve.Features;

/// <summary>
/// 把 BepInEx ConfigFile（F1 配置菜单）按纹章分节绑定成纯数值 options。
/// 配置非法时整体回退默认值并告警，避免带病数值进入玩法。
/// </summary>
public static class BalanceBinder
{
    public static BalanceOptions Bind(ConfigFile config, ManualLogSource log)
    {
        var options = new BalanceOptions(
            BindHunter(config),
            BindSilkMother(config),
            BindSafety(config),
            BindHealth(config),
            BindTools(config),
            BindRage(config));

        var errors = options.Validate();
        if (errors.Count == 0) return options;

        foreach (var error in errors) log.LogWarning($"Balance config invalid: {error}");
        log.LogWarning("Falling back to balance defaults; fix values in F1 config and restart.");
        return BalanceOptions.Defaults;
    }

    private static HunterBalanceOptions BindHunter(ConfigFile config) => new(
        Enabled: config.Bind("Hunter", "Enabled", true, "Enable Hunter crest module (startup condition).").Value,
        StackDurationSeconds: config.Bind("Hunter", "StackDurationSeconds", 10.0, "Combo stack duration in seconds (HUN-004).").Value,
        Level2Threshold: config.Bind("Hunter", "Level2Threshold", 6, "Stacks required for level 2 (HUN-002).").Value,
        Level3Threshold: config.Bind("Hunter", "Level3Threshold", 12, "Stacks required for level 3 (HUN-003).").Value,
        Level2CharmOffset: config.Bind("Hunter", "Level2CharmOffset", 1, "Temporary charm level offset at level 2 (HUN-002).").Value,
        Level3CharmOffset: config.Bind("Hunter", "Level3CharmOffset", 2, "Temporary charm level offset at level 3 (HUN-003).").Value,
        RageMinStacks: config.Bind("Hunter", "RageMinStacks", 6, "Minimum stacks when entering rage (HUN-021).").Value,
        SuperRageHitsPerBonus: config.Bind("Hunter", "SuperRageHitsPerBonus", 6, "Attacks per super-rage damage bonus (HUN-024).").Value,
        SuperRageFlatDamagePerBonus: config.Bind("Hunter", "SuperRageFlatDamagePerBonus", 5.0, "Flat damage added per super-rage bonus (HUN-024).").Value,
        SuperRageDurationSeconds: config.Bind("Hunter", "SuperRageDurationSeconds", 10.0, "Super rage duration in seconds (HUN-024).").Value,
        DashAttackRangeMultiplier: config.Bind("Hunter", "DashAttackRangeMultiplier", 1.0, "Dash attack range multiplier [待实测] (HUN-005).").Value,
        DashAttackPierce: config.Bind("Hunter", "DashAttackPierce", true, "Dash attack pierces enemies [待实测] (HUN-005).").Value,
        DashInvulnerabilitySeconds: config.Bind("Hunter", "DashInvulnerabilitySeconds", 0.1, "Dash attack invulnerability seconds [待实测] (HUN-005).").Value,
        DiceCritChanceL1: config.Bind("Hunter", "DiceCritChanceL1", 0.03, "Dice crit chance at level 1 (HUN-030).").Value,
        DiceCritChanceL2: config.Bind("Hunter", "DiceCritChanceL2", 0.05, "Dice crit chance at level 2 (HUN-030).").Value,
        DiceCritChanceL3: config.Bind("Hunter", "DiceCritChanceL3", 0.07, "Dice crit chance at level 3 (HUN-030).").Value,
        EnhancedDiceCritBonusL1: config.Bind("Hunter", "EnhancedDiceCritBonusL1", 0.01, "Enhanced dice crit bonus at level 1 [待实测] (HUN-030).").Value,
        EnhancedDiceCritBonusL2: config.Bind("Hunter", "EnhancedDiceCritBonusL2", 0.02, "Enhanced dice crit bonus at level 2 [待实测] (HUN-030).").Value);

    private static SilkMotherBalanceOptions BindSilkMother(ConfigFile config) => new(
        Enabled: config.Bind("SilkMother", "Enabled", true, "Enable Silk Mother crest module (startup condition).").Value,
        MaxStage: config.Bind("SilkMother", "MaxStage", 12, "Maximum enhancement stage (MOT-006).").Value,
        StageCostSilk: config.Bind("SilkMother", "StageCostSilk", 9, "Silk cost to enter/raise a stage (MOT-001/006).").Value,
        SilkPerMaskDamage: config.Bind("SilkMother", "SilkPerMaskDamage", 3, "Silk consumed per mask of damage (MOT-002).").Value,
        SilkCapWhileEnhanced: config.Bind("SilkMother", "SilkCapWhileEnhanced", 99, "Silk cap while enhanced (MOT-005).").Value,
        MinimumSilkToEnter: config.Bind("SilkMother", "MinimumSilkToEnter", 9, "Minimum silk required to enter/keep enhancement (MOT-005).").Value);

    private static RageBalanceOptions BindRage(ConfigFile config) => new(
        Enabled: config.Bind("Rage", "Enabled", true, "Enable the shared rage/super-rage system.").Value,
        SuperRageDurationSeconds: config.Bind(
            "Rage", "SuperRageDurationSeconds", 10.0,
            "Default super-rage duration in seconds (overridden by crest behaviors such as HUN-024).").Value,
        AttacksPerBonus: config.Bind(
            "Rage", "AttacksPerBonus", 6,
            "Default attacks per super-rage bonus tick (overridden by crest behaviors).").Value,
        AutoSuperRageEnabled: config.Bind(
            "Rage", "AutoSuperRageEnabled", true,
            "Allow automatic super rage when generic conditions are met.").Value,
        ResetBonusOnDamage: config.Bind(
            "Rage", "ResetBonusOnDamage", false,
            "Clear accumulated super-rage bonus when damaged. Default false: hit does not clear, only timer expiry clears (HUN-024).").Value,
        WandererDamageMultiplier: config.Bind(
            "Rage", "WandererDamageMultiplier", 1.75,
            "Wanderer normal-rage damage multiplier for needle/melee damage (WAN-020).").Value,
        WitchDashDamageMultiplier: config.Bind(
            "Rage", "WitchDashDamageMultiplier", 1.0,
            "Witch normal-rage dash damage multiplier relative to current nail damage (WIT-020; default 1.0 = same as a normal attack) [待实测].").Value,
        WitchSawbladeCritChance: config.Bind(
            "Rage", "WitchSawbladeCritChance", 0.1,
            "Witch normal-rage sawblade (Brolly Spike) crit chance (WIT-021) [待实测].").Value,
        WitchSawbladeToolId: config.Bind(
            "Rage", "WitchSawbladeToolId", "Brolly Spike",
            "Tool id whose hits may crit while Witch normal rage is active (WIT-021; E1 tool name used by ToolCatalog/blue tool patches).").Value,
        ArchitectToolDamageMultiplier: config.Bind(
            "Rage", "ArchitectToolDamageMultiplier", 1.75,
            "Architect normal-rage multiplier for all tool damage (ARC-020 phase-1 scope).").Value,
        ShamanCritChance: config.Bind(
            "Rage", "ShamanCritChance", 0.1,
            "Shaman normal-rage crit chance for wave and charge-slash hits (SHA-021).").Value,
        ShamanWaveSilkPerHit: config.Bind(
            "Rage", "ShamanWaveSilkPerHit", 1,
            "Silk gained per wave hit during Shaman normal rage (SHA-020).").Value,
        WandererSuperRageCritPerBonus: config.Bind(
            "Rage", "WandererSuperRageCritPerBonus", 0.02,
            "Wanderer super-rage crit chance gained per 6 hits (WAN-021).").Value,
        ReaperExplosionDamageMultiplier: config.Bind(
            "Rage", "ReaperExplosionDamageMultiplier", 1.0,
            "Reaper super-rage crit explosion damage multiplier relative to the final crit hit damage (REA-024) [待实测].").Value,
        ReaperExplosionRadius: config.Bind(
            "Rage", "ReaperExplosionRadius", 3.0,
            "Reaper super-rage crit explosion radius in meters (REA-024) [待实测].").Value,
        BeastSuperRageRepairCap: config.Bind(
            "Rage", "BeastSuperRageRepairCap", 6,
            "Beast super-rage shard-repair charge cap (BEA-023, xlsx).").Value,
        WitchDashSilkPerHit: config.Bind(
            "Rage", "WitchDashSilkPerHit", 1,
            "Silk restored per dash hit during Witch super rage (WIT-024, xlsx) [待实测].").Value,
        WitchSuperRageBindDamageMultiplier: config.Bind(
            "Rage", "WitchSuperRageBindDamageMultiplier", 2.0,
            "Witch super-rage bind heal-skill damage multiplier (WIT-025, xlsx) [待实测].").Value,
        WitchSuperRageBindRangeMultiplier: config.Bind(
            "Rage", "WitchSuperRageBindRangeMultiplier", 2.0,
            "Witch super-rage bind heal-skill range multiplier (WIT-025, xlsx) [待实测].").Value,
        ArchitectToolSilkPerHit: config.Bind(
            "Rage", "ArchitectToolSilkPerHit", 1,
            "Silk restored per tool hit during Architect super rage (ARC-022, xlsx) [待实测].").Value);

    private static SafetyOptions BindSafety(ConfigFile config) => new(
        MaxCriticalChance: config.Bind("Safety", "MaxCriticalChance", 1.0, "Global critical chance clamp.").Value,
        MaxDamageMultiplier: config.Bind("Safety", "MaxDamageMultiplier", 50.0, "Global damage multiplier clamp.").Value,
        MaxAdditionalDamageDepth: config.Bind("Safety", "MaxAdditionalDamageDepth", 1, "Max additional-damage recursion depth.").Value,
        MaxInvulnerabilityLeaseSeconds: config.Bind("Safety", "MaxInvulnerabilityLeaseSeconds", 10.0, "Max invulnerability lease duration.").Value);

    private static HealthBalanceOptions BindHealth(ConfigFile config) => new(
        Enabled: config.Bind("Health", "Enabled", true, "Enable marked health systems (startup condition).").Value,
        LifebloodSyringeToolId: config.Bind(
            "Health", "LifebloodSyringeToolId", "Lifeblood Syringe",
            "生质液瓶工具 ID [U/E3 待探针] (SYS-HEALTH-009).").Value,
        BeastEnhancementHealCap: config.Bind(
            "Health", "BeastEnhancementHealCap", 0,
            "野兽强化期回血配额 [待实测]；0=禁用配额追踪 (BEA-003).").Value,
        BeastChargedAttackHealAtQuota: config.Bind(
            "Health", "BeastChargedAttackHealAtQuota", true,
            "蓄力攻击在强化回血配额到达时依然回 1 格 (BEA-003).").Value);

    private static ToolBalanceOptions BindTools(ConfigFile config) => new(
        Enabled: config.Bind("Tools", "Enabled", true, "Enable virtual tool systems (startup condition).").Value,
        MagazineCapacity: config.Bind("Tools", "MagazineCapacity", 80, "Architect magazine capacity (ARC-034).").Value,
        ToolReplenishTarget: config.Bind("Tools", "ToolReplenishTarget", 1, "Virtual tool replenish target count.").Value,
        Upgrades: new ToolUpgradeBalanceOptions(
            Enabled: config.Bind("Tools.Upgrades", "Enabled", true, "Enable tool upgrade system (SYS-TOOL-001).").Value,
            ResetOnCrestSwitch: config.Bind("Tools.Upgrades", "ResetOnCrestSwitch", true, "Clear tool upgrade levels on crest switch (SYS-TOOL-002).").Value,
            ResetOnBench: config.Bind("Tools.Upgrades", "ResetOnBench", true, "Clear tool upgrade levels on bench rest (SYS-TOOL-002).").Value,
            ResetOnDeath: config.Bind("Tools.Upgrades", "ResetOnDeath", true, "Clear tool upgrade levels on death (SYS-TOOL-002).").Value,
            ResetOnSceneChange: config.Bind("Tools.Upgrades", "ResetOnSceneChange", false, "Clear tool upgrade levels on scene change (SYS-TOOL-002).").Value,
            MaxDamageMultiplier: config.Bind("Tools.Upgrades", "MaxDamageMultiplier", 50.0, "Global tool damage multiplier clamp [待实测] (SYS-TOOL-003).").Value,
            MaxAmmoMultiplier: config.Bind("Tools.Upgrades", "MaxAmmoMultiplier", 10.0, "Global tool ammo multiplier clamp [待实测] (SYS-TOOL-003).").Value,
            MinCostMultiplier: config.Bind("Tools.Upgrades", "MinCostMultiplier", 0.5, "Minimum tool cost multiplier [待实测] (SYS-TOOL-003).").Value,
            MinCooldownMultiplier: config.Bind("Tools.Upgrades", "MinCooldownMultiplier", 0.2, "Minimum tool cooldown multiplier [待实测] (SYS-TOOL-003).").Value,
            Red: BindToolColor(config, "Red"),
            Blue: BindToolColor(config, "Blue"),
            Yellow: BindToolColor(config, "Yellow"),
            Skill: BindToolColor(config, "Skill")));

    private static ToolColorUpgradeOptions BindToolColor(ConfigFile config, string color) => new(
        Enabled: config.Bind($"Tools.Upgrades.{color}", "Enabled", true, $"Enable upgrades for {color} tools (SYS-TOOL-001).").Value,
        MaxLevel: config.Bind($"Tools.Upgrades.{color}", "MaxLevel", 3, $"{color} tool max upgrade level [待实测] (SYS-TOOL-002).").Value,
        DamageMultiplierPerLevel: config.Bind($"Tools.Upgrades.{color}", "DamageMultiplierPerLevel", 1.10, $"{color} tool damage multiplier per level [待实测] (SYS-TOOL-001).").Value,
        AmmoMultiplierPerLevel: config.Bind($"Tools.Upgrades.{color}", "AmmoMultiplierPerLevel", 1.15, $"{color} tool ammo multiplier per level [待实测] (SYS-TOOL-001).").Value,
        CostMultiplierPerLevel: config.Bind($"Tools.Upgrades.{color}", "CostMultiplierPerLevel", 0.95, $"{color} tool resource cost multiplier per level [待实测] (SYS-TOOL-001).").Value,
        CooldownMultiplierPerLevel: config.Bind($"Tools.Upgrades.{color}", "CooldownMultiplierPerLevel", 0.95, $"{color} tool cooldown multiplier per level [待实测] (SYS-TOOL-001).").Value);
}
