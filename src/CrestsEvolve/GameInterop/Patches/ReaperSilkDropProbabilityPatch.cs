using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// REA-060 丝球掉率：GetReaperPayout 期间把 reaperBundleDrops 概率临时写为
/// 15/50/35，原始方法执行后恢复（Finalizer 保证异常时也恢复）。
/// reaperBundleDrops / Probability 均为 E3 候选，反射缓存一次；缺失则永久禁用。
/// </summary>
public static class ReaperSilkDropProbabilityPatch
{
    public static bool Enabled { get; set; }

    private static FieldInfo? _dropsField;
    private static FieldInfo? _probabilityField;
    private static bool _checked;
    private static bool _available;
    private static bool _warned;
    private static float[]? _saved;

    public static void Prefix(HeroController __instance)
    {
        if (!Enabled || !ReaperPassiveBridge.IsDropRateWindowActive()) return;
        if (!EnsureAvailable()) return;

        try
        {
            var drops = _dropsField!.GetValue(__instance) as Array;
            if (drops == null || drops.Length < 3) return;
            _saved = new float[3];
            for (var i = 0; i < 3; i++)
            {
                var element = drops.GetValue(i);
                if (element == null)
                {
                    _saved = null;
                    return;
                }
                _saved[i] = Convert.ToSingle(_probabilityField!.GetValue(element));
                _probabilityField.SetValue(element, i == 0 ? 0.15f : i == 1 ? 0.50f : 0.35f);
            }
        }
        catch (Exception ex)
        {
            _saved = null;
            WarnOnce(ex);
        }
    }

    public static void Restore()
    {
        if (_saved == null) return;
        try
        {
            var hero = HeroController.instance;
            if (hero == null) return;
            var drops = _dropsField!.GetValue(hero) as Array;
            if (drops == null || drops.Length < 3) return;
            for (var i = 0; i < 3; i++)
            {
                var element = drops.GetValue(i);
                if (element == null) continue;
                _probabilityField!.SetValue(element, _saved[i]);
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
        finally
        {
            _saved = null;
        }
    }

    private static bool EnsureAvailable()
    {
        if (_checked) return _available;
        _checked = true;
        try
        {
            _dropsField = AccessTools.Field(typeof(HeroController), "reaperBundleDrops");
            if (_dropsField == null || _dropsField.FieldType == null || !_dropsField.FieldType.IsArray)
            {
                WarnOnce(new InvalidOperationException("reaperBundleDrops field not found or not an array"));
                return false;
            }
            var elementType = _dropsField.FieldType.GetElementType();
            _probabilityField = AccessTools.Field(elementType, "Probability");
            if (_probabilityField == null)
            {
                WarnOnce(new InvalidOperationException("Probability field not found on bundle drop element"));
                return false;
            }
            _available = true;
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
        return _available;
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        Debug.LogWarning($"[ReaperSilkDrop] {ex.GetType().Name}: {ex.Message}");
    }
}
