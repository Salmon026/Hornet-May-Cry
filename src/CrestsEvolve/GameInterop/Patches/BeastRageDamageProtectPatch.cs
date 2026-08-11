using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 野兽强化不因受伤被打断/扣时：HeroController.TakeDamage 内会
/// `RageEffectTimeLeft -= WarriorRageDamagedRemoveTime`（E1 反编译）；
/// Prefix 缓存、Postfix 还原，等价于跳过该扣减。
/// </summary>
public static class BeastRageDamageProtectPatch
{
    public static Func<bool> IsActive { get; set; } = () => false;

    private static readonly FieldInfo _warriorStateField =
        AccessTools.Field(typeof(HeroController), "warriorState");
    private static ManualLogSource? _log;
    private static bool _warned;
    private static float _savedEffect;
    private static float _savedHeal;
    private static bool _saved;

    public static void Configure(ManualLogSource log) => _log = log;

    public static void Prefix(HeroController __instance)
    {
        _saved = false;
        if (!IsActive() || _warriorStateField == null) return;
        try
        {
            var state = (HeroController.WarriorCrestStateInfo)_warriorStateField.GetValue(__instance);
            if (!state.IsInRageMode) return;
            _savedEffect = state.RageEffectTimeLeft;
            _savedHeal = state.RageHealTimeLeft;
            _saved = true;
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static void Postfix(HeroController __instance)
    {
        if (!_saved || _warriorStateField == null) return;
        try
        {
            var state = (HeroController.WarriorCrestStateInfo)_warriorStateField.GetValue(__instance);
            state.RageEffectTimeLeft = _savedEffect;
            state.RageHealTimeLeft = _savedHeal;
            _warriorStateField.SetValue(__instance, state);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
        finally
        {
            _saved = false;
        }
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[BeastRageProtect] {ex.GetType().Name}: {ex.Message}");
    }
}
