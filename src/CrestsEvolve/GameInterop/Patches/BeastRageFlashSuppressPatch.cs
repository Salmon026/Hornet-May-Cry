using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// BEA-020：野兽普通亡怒（锁血模式）期间，抑制左上角狂暴闪动。
/// BindOrbHudFrame.PlayFrameAnim(string,int) 在进入狂暴时播放 warriorRageAnim（E1 反编译）；
/// 命中该动画且处于锁血模式时跳过。解锁（按治疗）后恢复原版闪动。
/// </summary>
public static class BeastRageFlashSuppressPatch
{
    private static ManualLogSource? _log;
    private static FieldInfo? _warriorRageAnimField;
    private static bool _warned;

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _warriorRageAnimField = AccessTools.Field(typeof(BindOrbHudFrame), "warriorRageAnim");
        if (_warriorRageAnimField == null)
        {
            _log.LogWarning("[BeastRageFlash] warriorRageAnim field not found; flash suppression disabled.");
        }
    }

    public static bool Prefix(BindOrbHudFrame __instance, string animName)
    {
        if (!BeastRageBridge.IsHealBlocked()) return true;
        if (string.IsNullOrEmpty(animName) || _warriorRageAnimField == null || __instance == null) return true;

        try
        {
            var warriorAnim = _warriorRageAnimField.GetValue(__instance) as string;
            if (!string.IsNullOrEmpty(warriorAnim) && string.Equals(animName, warriorAnim, StringComparison.Ordinal))
            {
                _log?.LogDebug("[BeastRageFlash] suppressed warrior rage HUD flash while heal-blocked.");
                return false;
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
        return true;
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[BeastRageFlash] suppression failed ({ex.GetType().Name}: {ex.Message}); flash falls back to vanilla.");
    }
}
