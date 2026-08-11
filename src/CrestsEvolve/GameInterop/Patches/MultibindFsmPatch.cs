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
/// 多重缚丝器（Multibind）等级 2/3 与白槽特殊功能：直接修改 Bind FSM
/// （Hero_Hornet | Bind / Spell Control，E1 静态 FSM dump）的数值 Action：
/// - Multi Bind：Heal Amount / Bind Amount / Bind Time（段数、每段治疗、段时长）；
/// - Witch Bind：ConvertBoolToInt 的 trueValue（Multibind 时每段治疗）。
/// 保存原始值，功能关闭/卸载或等级回 0 时恢复；找不到 FSM 只禁用并告警。
/// </summary>
public static class MultibindFsmPatch
{
    public static Func<string, int>? GetLevel;
    public static Func<string, bool>? IsEquippedInWhiteSlot;
    public static Func<string, bool>? IsEquipped;

    private static ManualLogSource? _log;
    private static bool _warned;
    private static readonly List<PlayMakerFSM> _patched = new();
    private static readonly ConditionalWeakTable<FsmStateAction, ActionValueCache> _cache = new();

    private sealed class ActionValueCache
    {
        public bool Stored;
        public bool IsInt;
        public bool IsFloat;
        public int OriginalInt;
        public float OriginalFloat;
    }

    private sealed class MultibindFsmMarker : MonoBehaviour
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
        if (__instance.GetComponent<MultibindFsmMarker>() != null)
        {
            ApplyValues(__instance);
            return;
        }
        if (__instance.GetState("Multi Bind") == null || __instance.GetState("Witch Bind") == null)
        {
            WarnOnce(new InvalidOperationException(
                $"Bind FSM states missing: Multi Bind={__instance.GetState("Multi Bind") != null}, " +
                $"Witch Bind={__instance.GetState("Witch Bind") != null}"));
            return;
        }
        __instance.gameObject.AddComponent<MultibindFsmMarker>();
        _patched.Add(__instance);
        ApplyValues(__instance);
        _log?.LogInfo("[Multibind] Bind FSM hooks installed (Multi Bind / Witch Bind).");
    }

    /// <summary>装备变化/换纹章/切场景时重算数值；等级回 0 且非白槽时恢复原版。</summary>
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

    public static void RageHealCapPostfix(HeroController __instance, ref int __result) =>
        ApplyHealCap(__instance, ref __result);

    public static void WitchHealCapPostfix(HeroController __instance, ref int __result) =>
        ApplyHealCap(__instance, ref __result);

    private static void ApplyHealCap(HeroController hero, ref int result)
    {
        if (hero == null || !ToolItemManager.IsToolEquipped("Multibind") || GetLevel == null) return;
        var values = MultibindValuesResolver.Resolve(
            GetLevel("Multibind"),
            IsEquippedInWhiteSlot?.Invoke("Multibind") ?? false);
        if (values.BeastWitchHealCap > result)
        {
            result = values.BeastWitchHealCap;
        }
    }

    private static void ApplyValues(PlayMakerFSM fsm, bool forceInactive = false)
    {
        try
        {
            var level = forceInactive || GetLevel == null ? 0 : GetLevel("Multibind");
            var white = !forceInactive && IsEquippedInWhiteSlot != null && IsEquippedInWhiteSlot("Multibind");
            var equipped = !forceInactive && IsEquipped != null && IsEquipped("Multibind");
            var active = ToolLevelGate.ShouldApply(level, white, equipped);
            var values = MultibindValuesResolver.Resolve(level, white);

            var multiBind = fsm.GetState("Multi Bind");
            if (multiBind != null)
            {
                foreach (var action in multiBind.Actions)
                {
                    if (action is SetIntValue setInt)
                    {
                        if (setInt.intVariable != null && setInt.intVariable.Name == "Heal Amount")
                        {
                            ApplyInt(setInt, active, values.HealPerSegment);
                        }
                        else if (setInt.intVariable != null && setInt.intVariable.Name == "Bind Amount")
                        {
                            ApplyInt(setInt, active, values.SegmentCount);
                        }
                    }
                    else if (action is SetFloatValue setFloat
                             && setFloat.floatVariable != null
                             && setFloat.floatVariable.Name == "Bind Time")
                    {
                        ApplyFloat(setFloat, active, values.SegmentSeconds);
                    }
                }
            }

            var witchBind = fsm.GetState("Witch Bind");
            if (witchBind != null)
            {
                foreach (var action in witchBind.Actions)
                {
                    if (action is ConvertBoolToInt convert
                        && convert.boolVariable != null
                        && convert.boolVariable.Name == "Is Multibind Equipped")
                    {
                        ApplyInt(convert, active, values.HealPerSegment);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static void ApplyInt(FsmStateAction action, bool active, int newValue)
    {
        var cache = _cache.GetOrCreateValue(action);
        cache.IsInt = true;
        if (!cache.Stored)
        {
            cache.Stored = true;
            cache.OriginalInt = ReadInt(action);
        }
        WriteInt(action, active ? newValue : cache.OriginalInt);
    }

    private static void ApplyFloat(FsmStateAction action, bool active, float newValue)
    {
        var cache = _cache.GetOrCreateValue(action);
        cache.IsFloat = true;
        if (!cache.Stored)
        {
            cache.Stored = true;
            cache.OriginalFloat = ReadFloat(action);
        }
        WriteFloat(action, active ? newValue : cache.OriginalFloat);
    }

    private static int ReadInt(FsmStateAction action)
    {
        if (action is SetIntValue setInt && setInt.intValue != null) return setInt.intValue.Value;
        if (action is ConvertBoolToInt convert && convert.trueValue != null) return convert.trueValue.Value;
        return 0;
    }

    private static void WriteInt(FsmStateAction action, int value)
    {
        if (action is SetIntValue setInt && setInt.intValue != null) setInt.intValue.Value = value;
        if (action is ConvertBoolToInt convert && convert.trueValue != null) convert.trueValue.Value = value;
    }

    private static float ReadFloat(FsmStateAction action) =>
        action is SetFloatValue setFloat && setFloat.floatValue != null ? setFloat.floatValue.Value : 0f;

    private static void WriteFloat(FsmStateAction action, float value)
    {
        if (action is SetFloatValue setFloat && setFloat.floatValue != null) setFloat.floatValue.Value = value;
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[Multibind] FSM hook disabled: {ex.GetType().Name}: {ex.Message}");
    }
}
