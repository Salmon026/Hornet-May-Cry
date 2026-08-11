using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Tools;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// SYS-TOOL-001/003/011 的游戏内接线：把 ToolUpgradeService 的倍率挂到工具入口。
/// 全部为薄补丁，等级与规则仍在 Core/Features；游戏内部成员来自 E1 反编译
/// （工具/反编译-2026-08-11_工具升级系统/）：
/// - HitInstance.RepresentingTool（工具伤害识别）；
/// - ToolItemManager.GetToolStorageAmount（弹药容量）；
/// - ToolItem.ReplenishUsageMultiplier（补弹费用）；
/// - ToolItemStates/Basic/LerpStates/ToggleState.Usage.ThrowCooldown（冷却）；
/// - ToolItemManager.ReportBoundAttackToolUsed（工具使用事件）。
/// </summary>
public static class ToolUpgradePatches
{
    /// <summary>由 ModBootstrap 注入：ToolItem -> 当前升级修饰；找不到/未启用时返回 null 表示不修饰。</summary>
    public static Func<ToolItem, ToolUpgradeModifiers?>? Resolve;

    /// <summary>工具使用事件（toolId, binding）薄转发，供 GameEventHub 发布。</summary>
    public static Action<string, string>? ToolUsed;

    private static ManualLogSource? _log;
    private static bool _warned;

    public static void Configure(ManualLogSource log) => _log = log;

    public static void HitDamagePrefix(ref HitInstance hitInstance)
    {
        var tool = hitInstance.RepresentingTool;
        if (tool == null) return;
        var totalMultiplier = 1.0;
        var modifiers = ResolveFor(tool);
        if (modifiers != null)
        {
            totalMultiplier *= modifiers.DamageMultiplier;
        }
        totalMultiplier *= BlueToolEffectPatches.GetDamageMultiplier(tool.name);
        if (totalMultiplier <= 1.0) return;
        hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * totalMultiplier);
    }

    public static void GetToolStorageAmountPostfix(ToolItem __instance, ref int __result)
    {
        if (BlueToolEffectPatches.IsShellSatchelAbsoluteStorageActive(__instance)) return;
        var modifiers = ResolveFor(__instance);
        if (modifiers == null) return;
        __result = ToolUpgradeService.ApplyAmmoCapacity(__result, modifiers);
    }

    public static void ReplenishUsageMultiplierPostfix(ToolItem __instance, ref float __result)
    {
        if (BlueToolEffectPatches.IsShellSatchelWhiteFixedCostActive()) return;
        var modifiers = ResolveFor(__instance);
        if (modifiers == null) return;
        // 费用倍率直接作用在游戏自己的补弹成本系数上（与 ReplenishTools 的挂点一致，E3 行为参考）。
        __result *= (float)modifiers.CostMultiplier;
    }

    public static void UsageCooldownPostfix(ToolItem __instance, ref ToolItem.UsageOptions __result)
    {
        var modifiers = ResolveFor(__instance);
        if (modifiers == null || __result.ThrowCooldown <= 0f) return;
        __result.ThrowCooldown *= (float)modifiers.CooldownMultiplier;
    }

    public static void ReportBoundAttackToolUsedPostfix(AttackToolBinding binding)
    {
        try
        {
            var tool = ToolItemManager.GetBoundAttackTool(binding, ToolEquippedReadSource.Active);
            if (tool != null)
            {
                ToolUsed?.Invoke(tool.name, binding.ToString());
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static ToolUpgradeModifiers? ResolveFor(ToolItem tool)
    {
        if (tool == null || Resolve == null) return null;
        try
        {
            return Resolve(tool);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return null;
        }
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[ToolUpgrade] patch resolve failed: {ex.Message}");
    }
}
