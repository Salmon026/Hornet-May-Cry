using System;
using System.Collections.Generic;

namespace CrestsEvolve.Core.Tools;

/// <summary>
/// 工具升级系统数值配置。默认值均为 [待实测]，只作为保守占位；
/// 游戏内确认前不得把本配置写成“唯一正确值”。
/// </summary>
public sealed record ToolColorUpgradeOptions(
    bool Enabled,
    int MaxLevel,
    double DamageMultiplierPerLevel,
    double AmmoMultiplierPerLevel,
    double CostMultiplierPerLevel,
    double CooldownMultiplierPerLevel)
{
    public static ToolColorUpgradeOptions Defaults { get; } = new(
        Enabled: true,
        MaxLevel: 3,
        DamageMultiplierPerLevel: 1.10, // [待实测]
        AmmoMultiplierPerLevel: 1.15, // [待实测]
        CostMultiplierPerLevel: 0.95, // [待实测]
        CooldownMultiplierPerLevel: 0.95); // [待实测]

    public IReadOnlyList<string> Validate(string color)
    {
        var errors = new List<string>();
        if (MaxLevel is < 0 or > 99) errors.Add($"Tools.Upgrades.{color}.MaxLevel must be in [0,99]");
        if (DamageMultiplierPerLevel < 1.0) errors.Add($"Tools.Upgrades.{color}.DamageMultiplierPerLevel must be >= 1");
        if (AmmoMultiplierPerLevel < 1.0) errors.Add($"Tools.Upgrades.{color}.AmmoMultiplierPerLevel must be >= 1");
        if (CostMultiplierPerLevel is <= 0 or > 1.0) errors.Add($"Tools.Upgrades.{color}.CostMultiplierPerLevel must be in (0,1]");
        if (CooldownMultiplierPerLevel is <= 0 or > 1.0) errors.Add($"Tools.Upgrades.{color}.CooldownMultiplierPerLevel must be in (0,1]");
        return errors;
    }
}

/// <summary>
/// 工具升级系统的总开关、重置策略与全局钳制。
/// </summary>
public sealed record ToolUpgradeBalanceOptions(
    bool Enabled,
    bool ResetOnCrestSwitch,
    bool ResetOnBench,
    bool ResetOnDeath,
    bool ResetOnSceneChange,
    double MaxDamageMultiplier,
    double MaxAmmoMultiplier,
    double MinCostMultiplier,
    double MinCooldownMultiplier,
    ToolColorUpgradeOptions Red,
    ToolColorUpgradeOptions Blue,
    ToolColorUpgradeOptions Yellow,
    ToolColorUpgradeOptions Skill)
{
    public static ToolUpgradeBalanceOptions Defaults { get; } = new(
        Enabled: true,
        ResetOnCrestSwitch: true,
        ResetOnBench: true,
        ResetOnDeath: true,
        ResetOnSceneChange: false,
        MaxDamageMultiplier: 50.0,
        MaxAmmoMultiplier: 10.0, // [待实测]
        MinCostMultiplier: 0.5, // [待实测]
        MinCooldownMultiplier: 0.2, // [待实测]
        Red: ToolColorUpgradeOptions.Defaults,
        Blue: ToolColorUpgradeOptions.Defaults,
        Yellow: ToolColorUpgradeOptions.Defaults,
        Skill: ToolColorUpgradeOptions.Defaults);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (MaxDamageMultiplier < 1.0) errors.Add("Tools.Upgrades.MaxDamageMultiplier must be >= 1");
        if (MaxAmmoMultiplier < 1.0) errors.Add("Tools.Upgrades.MaxAmmoMultiplier must be >= 1");
        if (MinCostMultiplier is < 0 or > 1.0) errors.Add("Tools.Upgrades.MinCostMultiplier must be in [0,1]");
        if (MinCooldownMultiplier is < 0 or > 1.0) errors.Add("Tools.Upgrades.MinCooldownMultiplier must be in [0,1]");
        errors.AddRange(Red.Validate("Red"));
        errors.AddRange(Blue.Validate("Blue"));
        errors.AddRange(Yellow.Validate("Yellow"));
        errors.AddRange(Skill.Validate("Skill"));
        return errors;
    }

    public ToolColorUpgradeOptions For(ToolColorKind color) => color switch
    {
        ToolColorKind.Red => Red,
        ToolColorKind.Blue => Blue,
        ToolColorKind.Yellow => Yellow,
        _ => Skill,
    };
}
