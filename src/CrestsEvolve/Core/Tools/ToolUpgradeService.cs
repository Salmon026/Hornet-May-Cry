using System;
using System.Collections.Generic;
using CrestsEvolve.Core.State;

namespace CrestsEvolve.Core.Tools;

/// <summary>
/// 工具升级系统唯一所有者（SYS-TOOL-001/002/003）：
/// - 只保存运行时等级，不写 PlayerData.Tools 永久值（SYS-TOOL-004）；
/// - 按工具颜色解析倍率并做全局钳制；
/// - 升级等级来源（UI/道具/存档）尚未绑定，由 Feature/探针后续接入。
/// </summary>
public sealed class ToolUpgradeService
{
    private readonly ToolUpgradeBalanceOptions _options;
    private readonly double _safetyMaxDamageMultiplier;
    private readonly Dictionary<string, int> _levels = new(StringComparer.Ordinal);
    private long _revision;

    public ToolUpgradeService(ToolUpgradeBalanceOptions options, double safetyMaxDamageMultiplier)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _safetyMaxDamageMultiplier = safetyMaxDamageMultiplier;
    }

    public long Revision => _revision;
    public bool Enabled => _options.Enabled;

    public int GetLevel(string toolId)
    {
        if (string.IsNullOrWhiteSpace(toolId)) throw new ArgumentException("Tool id is required.", nameof(toolId));
        return _levels.TryGetValue(toolId, out var level) ? level : 0;
    }

    /// <summary>
    /// 设置某工具的升级等级；等级会按该颜色配置的 MaxLevel 在解析时钳制。
    /// 返回 true 表示值发生了变化。
    /// </summary>
    public bool SetLevel(string toolId, int level)
    {
        if (string.IsNullOrWhiteSpace(toolId)) throw new ArgumentException("Tool id is required.", nameof(toolId));
        if (level < 0) throw new ArgumentOutOfRangeException(nameof(level));
        var clamped = Math.Min(level, MaxLevelForAnyColor());
        if (_levels.TryGetValue(toolId, out var current) && current == clamped) return false;
        _levels[toolId] = clamped;
        _revision++;
        return true;
    }

    public int ResetLevels(ResetReason reason)
    {
        var count = _levels.Count;
        if (count == 0) return 0;
        _levels.Clear();
        _revision++;
        return count;
    }

    /// <summary>
    /// 解析某工具当前等级的修饰倍率；未启用/未知颜色时返回恒等修饰。
    /// </summary>
    public ToolUpgradeModifiers Resolve(string toolId, ToolColorKind color)
    {
        if (string.IsNullOrWhiteSpace(toolId)) throw new ArgumentException("Tool id is required.", nameof(toolId));
        if (!_options.Enabled) return ToolUpgradeModifiers.Identity(toolId, color);

        var colorOptions = _options.For(color);
        if (!colorOptions.Enabled) return ToolUpgradeModifiers.Identity(toolId, color);

        var raw = GetLevel(toolId);
        var level = Math.Clamp(raw, 0, colorOptions.MaxLevel);

        var damage = Math.Pow(colorOptions.DamageMultiplierPerLevel, level);
        damage = Math.Min(damage, Math.Max(1.0, Math.Min(_options.MaxDamageMultiplier, _safetyMaxDamageMultiplier)));

        var ammo = Math.Pow(colorOptions.AmmoMultiplierPerLevel, level);
        ammo = Math.Min(ammo, Math.Max(1.0, _options.MaxAmmoMultiplier));

        var cost = Math.Pow(colorOptions.CostMultiplierPerLevel, level);
        cost = Math.Max(cost, Math.Clamp(_options.MinCostMultiplier, 0.0, 1.0));

        var cooldown = Math.Pow(colorOptions.CooldownMultiplierPerLevel, level);
        cooldown = Math.Max(cooldown, Math.Clamp(_options.MinCooldownMultiplier, 0.0, 1.0));

        return new ToolUpgradeModifiers(toolId, color, level, damage, ammo, cost, cooldown);
    }

    public static double ApplyDamage(double baseDamage, ToolUpgradeModifiers modifiers)
    {
        if (baseDamage < 0) throw new ArgumentOutOfRangeException(nameof(baseDamage));
        return baseDamage * modifiers.DamageMultiplier;
    }

    public static int ApplyAmmoCapacity(int baseCapacity, ToolUpgradeModifiers modifiers)
    {
        if (baseCapacity < 0) throw new ArgumentOutOfRangeException(nameof(baseCapacity));
        return (int)Math.Round(baseCapacity * modifiers.AmmoMultiplier);
    }

    public static int ApplyCost(int baseCost, ToolUpgradeModifiers modifiers)
    {
        if (baseCost < 0) throw new ArgumentOutOfRangeException(nameof(baseCost));
        if (baseCost == 0) return 0;
        var scaled = (int)Math.Round(baseCost * modifiers.CostMultiplier);
        return Math.Max(1, scaled);
    }

    public static double ApplyCooldown(double baseCooldown, ToolUpgradeModifiers modifiers)
    {
        if (baseCooldown < 0) throw new ArgumentOutOfRangeException(nameof(baseCooldown));
        return baseCooldown * modifiers.CooldownMultiplier;
    }

    private int MaxLevelForAnyColor()
    {
        var max = 0;
        foreach (var color in new[] { ToolColorKind.Red, ToolColorKind.Blue, ToolColorKind.Yellow, ToolColorKind.Skill })
            max = Math.Max(max, _options.For(color).MaxLevel);
        return max;
    }
}
