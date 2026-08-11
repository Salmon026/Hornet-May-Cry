using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using CrestsEvolve.Features.Tools;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// Sprintmaster 等级 2/3 速度：运行时修改 `Hero_Hornet | Sprint` 与 `Hero_Hornet | Init`
/// （Scuttle 状态所在 FSM，E1 FSM dump）中所有 boolVariable2 == "Sprintmaster Active" 的
/// ConvertDoubleBoolToFloat：oneTrueValue = bothFalseValue × 等级倍率。
/// Sprint FSM：L2=×2.0、L3=×2.5（原版 +50% 等比，用户确认）；Scuttle 协同：L2=×1.54、L3=×1.81。
/// 缓存原值，等级回 0/卸载恢复；找不到 FSM 只禁用并告警。
/// </summary>
public static class SprintmasterFsmPatch
{
    public static Func<string, int>? GetLevel;
    public static Func<string, bool>? IsEquipped;

    private static ManualLogSource? _log;
    private static bool _warned;
    private static readonly List<PlayMakerFSM> _patched = new();
    private static readonly ConditionalWeakTable<ConvertDoubleBoolToFloat, SpeedCache> _cache = new();

    private sealed class SpeedCache
    {
        public bool Stored;
        public float BothFalse;
        public float OneTrue;
        public float BothTrue;
    }

    private sealed class SprintmasterFsmMarker : MonoBehaviour
    {
    }

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _warned = false;
    }

    public static void OnFsmStart(PlayMakerFSM __instance)
    {
        if (__instance == null || __instance.Fsm == null) return;
        var fsmName = __instance.FsmName;
        if (fsmName != "Sprint" && fsmName != "Init") return;
        if (__instance.gameObject == null
            || !__instance.gameObject.name.StartsWith("Hero_Hornet", StringComparison.Ordinal))
        {
            return;
        }
        if (__instance.GetComponent<SprintmasterFsmMarker>() != null)
        {
            ApplyValues(__instance);
            return;
        }
        if (!HasSprintmasterActions(__instance))
        {
            return;
        }
        __instance.gameObject.AddComponent<SprintmasterFsmMarker>();
        _patched.Add(__instance);
        ApplyValues(__instance);
        _log?.LogInfo($"[Sprintmaster] FSM hook installed ({fsmName} speed actions).");
    }

    public static void RefreshAll()
    {
        for (var i = _patched.Count - 1; i >= 0; i--)
        {
            var fsm = _patched[i];
            if (fsm == null)
            {
                _patched.RemoveAt(i);
                continue;
            }
            ApplyValues(fsm);
        }
    }

    public static void RestoreAll()
    {
        foreach (var fsm in _patched)
        {
            if (fsm == null) continue;
            ApplyValues(fsm, forceInactive: true);
        }
        _patched.Clear();
    }

    private static bool HasSprintmasterActions(PlayMakerFSM fsm)
    {
        foreach (var state in fsm.FsmStates)
        {
            foreach (var action in state.Actions)
            {
                if (action is ConvertDoubleBoolToFloat convert
                    && convert.boolVariable2 != null
                    && convert.boolVariable2.Name == "Sprintmaster Active")
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static void ApplyValues(PlayMakerFSM fsm, bool forceInactive = false)
    {
        try
        {
            var level = forceInactive || GetLevel == null ? 0 : GetLevel("Sprintmaster");
            var isSprintFsm = string.Equals(fsm.FsmName, "Sprint", StringComparison.Ordinal);
            var equipped = !forceInactive && IsEquipped != null && IsEquipped("Sprintmaster");
            var active = ToolLevelGate.ShouldApply(level, false, equipped);
            var fx = ToolCatalog.Find("Sprintmaster")?.ResolveEffects(level, false) ?? ToolEffectSpec.None;
            var multiplier = isSprintFsm ? fx.SprintmasterSpeedMultiplier : fx.SprintmasterScuttleSpeedMultiplier;
            foreach (var state in fsm.FsmStates)
            {
                foreach (var action in state.Actions)
                {
                    if (action is not ConvertDoubleBoolToFloat convert) continue;
                    if (convert.boolVariable2 == null || convert.boolVariable2.Name != "Sprintmaster Active") continue;
                    if (convert.oneTrueValue == null || convert.bothFalseValue == null) continue;
                    var cache = _cache.GetOrCreateValue(convert);
                    if (!cache.Stored)
                    {
                        cache.Stored = true;
                        cache.BothFalse = convert.bothFalseValue.Value;
                        cache.OneTrue = convert.oneTrueValue.Value;
                        cache.BothTrue = convert.bothTrueValue.Value;
                    }
                    convert.oneTrueValue.Value = active && multiplier > 0.0
                        ? cache.BothFalse * (float)multiplier
                        : cache.OneTrue;
                    convert.bothTrueValue.Value = active && multiplier > 0.0
                        ? cache.BothFalse * (float)multiplier
                        : cache.BothTrue;
                }
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[Sprintmaster] FSM hook disabled: {ex.GetType().Name}: {ex.Message}");
    }
}
