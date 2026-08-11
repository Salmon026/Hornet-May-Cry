using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using CrestsEvolve.Features.Tools;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 注丝套针（Quickbind）等级 2/3 与白槽特殊功能：修改 Bind FSM
/// （Hero_Hornet | Bind / Spell Control）`Quick Bind?` 状态的
/// `FloatMultiply Bind Time *= multiplyBy`，按等级/白槽调整 Bind 时长。
/// 保存原值，等级回 0/卸载恢复；找不到 FSM 只禁用并告警。
/// </summary>
public static class QuickbindFsmPatch
{
    public static Func<string, int>? GetLevel;
    public static Func<string, bool>? IsEquippedInWhiteSlot;
    public static Func<string, bool>? IsEquipped;

    private static ManualLogSource? _log;
    private static bool _warned;
    private static readonly List<PlayMakerFSM> _patched = new();
    private static readonly ConditionalWeakTable<FsmStateAction, FloatCache> _cache = new();

    private sealed class FloatCache
    {
        public bool Stored;
        public float Original;
    }

    private sealed class QuickbindFsmMarker : MonoBehaviour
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
        if (fsmName != "Bind" && fsmName != "Spell Control") return;
        if (__instance.gameObject == null
            || !__instance.gameObject.name.StartsWith("Hero_Hornet", StringComparison.Ordinal))
        {
            return;
        }
        if (__instance.GetComponent<QuickbindFsmMarker>() != null)
        {
            ApplyValues(__instance);
            return;
        }
        var quickBind = __instance.GetState("Quick Bind?");
        if (quickBind == null)
        {
            WarnOnce(new InvalidOperationException("Bind FSM state 'Quick Bind?' missing."));
            return;
        }
        __instance.gameObject.AddComponent<QuickbindFsmMarker>();
        _patched.Add(__instance);
        ApplyValues(__instance);
        _log?.LogInfo("[Quickbind] Bind FSM hook installed (Quick Bind? multiply).");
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

    private static void ApplyValues(PlayMakerFSM fsm, bool forceInactive = false)
    {
        try
        {
            var level = forceInactive || GetLevel == null ? 0 : GetLevel("Quickbind");
            var white = !forceInactive && IsEquippedInWhiteSlot != null && IsEquippedInWhiteSlot("Quickbind");
            var equipped = !forceInactive && IsEquipped != null && IsEquipped("Quickbind");
            var active = ToolLevelGate.ShouldApply(level, white, equipped);
            var values = QuickbindValuesResolver.Resolve(level, white);

            var quickBind = fsm.GetState("Quick Bind?");
            if (quickBind == null) return;
            foreach (var action in quickBind.Actions)
            {
                if (action is FloatMultiply multiply
                    && multiply.floatVariable != null
                    && multiply.floatVariable.Name == "Bind Time")
                {
                    var cache = _cache.GetOrCreateValue(multiply);
                    if (!cache.Stored)
                    {
                        cache.Stored = true;
                        cache.Original = multiply.multiplyBy != null ? multiply.multiplyBy.Value : 0.6f;
                    }
                    if (multiply.multiplyBy != null)
                    {
                        multiply.multiplyBy.Value = active ? (float)values.DurationFactor : cache.Original;
                    }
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
        _log?.LogWarning($"[Quickbind] FSM hook disabled: {ex.GetType().Name}: {ex.Message}");
    }
}
