using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using CrestsEvolve.Features.Tools;
using GlobalSettings;
using HarmonyLib;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 磁石骰（Magnetite Dice）等级 2/3 对磁石胸针吸引延迟的加速，以及磁石胸针白槽“吸引碎片”。
/// 原版证据（E1 反编译）：CurrencyObjectBase.OnToolEquipsUpdated 在磁石装备时启动 Getter()，
/// Getter() 读取 magnetStartDelay / magnetAttractDelay / magnetStartMoveDuration；
/// MagnetToolIsEquipped() 决定是否吸引；ShellShard 是 CurrencyObjectBase 子类。
/// L2：两个延迟 ×0.5；L3：延迟与起始浮空时长归零（瞬间触发，飞行速度沿用原版）。
/// </summary>
public static class MagnetiteDiceMagnetPatch
{
    public static Func<string, int>? GetLevel;
    public static Func<string, bool>? IsEquippedInWhiteSlot;

    private static ManualLogSource? _log;
    private static bool _warned;
    private static FieldInfo? _startDelayField;
    private static FieldInfo? _attractDelayField;
    private static FieldInfo? _startMoveDurationField;
    private static FieldInfo? _minMaxStartField;
    private static FieldInfo? _minMaxEndField;
    private static readonly ConditionalWeakTable<CurrencyObjectBase, MagnetDelayCache> _cache = new();

    private sealed class MagnetDelayCache
    {
        public bool Stored;
        public float StartDelayMin;
        public float StartDelayMax;
        public float AttractDelayMin;
        public float AttractDelayMax;
        public float StartMoveDuration;
    }

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _warned = false;
        _startDelayField = AccessTools.Field(typeof(CurrencyObjectBase), "magnetStartDelay");
        _attractDelayField = AccessTools.Field(typeof(CurrencyObjectBase), "magnetAttractDelay");
        _startMoveDurationField = AccessTools.Field(typeof(CurrencyObjectBase), "magnetStartMoveDuration");
        var minMaxType = Type.GetType("TeamCherry.SharedUtils.MinMaxFloat, TeamCherry.SharedUtils");
        if (minMaxType != null)
        {
            _minMaxStartField = AccessTools.Field(minMaxType, "Start");
            _minMaxEndField = AccessTools.Field(minMaxType, "End");
        }
    }

    public static void OnToolEquipsUpdatedPrefix(CurrencyObjectBase __instance)
    {
        try
        {
            if (__instance == null) return;
            var level = GetLevel?.Invoke("Magnetite Dice") ?? 0;
            var active = level >= 2 && Gameplay.LuckyDiceTool.Status.IsEquipped;
            var fx = ToolCatalog.Find("Magnetite Dice")?.ResolveEffects(level, false) ?? ToolEffectSpec.None;
            var cache = _cache.GetOrCreateValue(__instance);
            if (!cache.Stored)
            {
                cache.Stored = true;
                cache.StartDelayMin = ReadMin(_startDelayField, __instance);
                cache.StartDelayMax = ReadMax(_startDelayField, __instance);
                cache.AttractDelayMin = ReadMin(_attractDelayField, __instance);
                cache.AttractDelayMax = ReadMax(_attractDelayField, __instance);
                cache.StartMoveDuration = _startMoveDurationField != null
                    ? (float)(_startMoveDurationField.GetValue(__instance) ?? 0f)
                    : 0f;
            }
            if (!active)
            {
                Restore(__instance, cache);
                return;
            }
            if (fx.LuckyDiceMagnetInstant)
            {
                WriteMinMax(_startDelayField, __instance, 0f, 0f);
                WriteMinMax(_attractDelayField, __instance, 0f, 0f);
                if (_startMoveDurationField != null)
                {
                    _startMoveDurationField.SetValue(__instance, 0f);
                }
                return;
            }
            var factor = fx.LuckyDiceMagnetDelayFactor;
            if (factor > 0.0 && factor < 1.0)
            {
                WriteMinMax(_startDelayField, __instance, cache.StartDelayMin * (float)factor, cache.StartDelayMax * (float)factor);
                WriteMinMax(_attractDelayField, __instance, cache.AttractDelayMin * (float)factor, cache.AttractDelayMax * (float)factor);
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static void MagnetToolIsEquippedPostfix(CurrencyObjectBase __instance, ref bool __result)
    {
        if (__result) return;
        if (!(__instance is ShellShard)) return;
        if (IsEquippedInWhiteSlot?.Invoke("Rosary Magnet") != true) return;
        // 磁石胸针白槽：碎片也被磁石吸引（E1 反编译 + Truinto E3 参考）。
        __result = true;
    }

    private static void Restore(CurrencyObjectBase instance, MagnetDelayCache cache)
    {
        WriteMinMax(_startDelayField, instance, cache.StartDelayMin, cache.StartDelayMax);
        WriteMinMax(_attractDelayField, instance, cache.AttractDelayMin, cache.AttractDelayMax);
        if (_startMoveDurationField != null)
        {
            _startMoveDurationField.SetValue(instance, cache.StartMoveDuration);
        }
    }

    private static float ReadMin(FieldInfo? field, CurrencyObjectBase instance)
    {
        if (field == null || _minMaxStartField == null) return 0f;
        var value = field.GetValue(instance);
        return value == null ? 0f : (float)(_minMaxStartField.GetValue(value) ?? 0f);
    }

    private static float ReadMax(FieldInfo? field, CurrencyObjectBase instance)
    {
        if (field == null || _minMaxEndField == null) return 0f;
        var value = field.GetValue(instance);
        return value == null ? 0f : (float)(_minMaxEndField.GetValue(value) ?? 0f);
    }

    private static void WriteMinMax(FieldInfo? field, CurrencyObjectBase instance, float min, float max)
    {
        if (field == null || _minMaxStartField == null || _minMaxEndField == null) return;
        var value = field.GetValue(instance);
        if (value == null) return;
        _minMaxStartField.SetValue(value, min);
        _minMaxEndField.SetValue(value, max);
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[MagnetiteDice] magnet patch disabled: {ex.GetType().Name}: {ex.Message}");
    }
}
