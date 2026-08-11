using System;
using System.Reflection;
using BepInEx.Logging;
using GlobalSettings;
using HarmonyLib;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 萨满奥术彗星的蓝色灵火：优先使用原版 HeroWispLantern.wispPrefab
/// （灵灯召唤的蓝色 wisp，E1 反编译），取不到时兜底 Effects.LifebloodHealEffect；
/// 在玩家位置生成并约 1 秒后销毁。
/// </summary>
public sealed class SpiritFlameSpawner
{
    private readonly ManualLogSource _log;
    private readonly FieldInfo? _wispPrefabField;
    private bool _warned;

    public SpiritFlameSpawner(ManualLogSource log)
    {
        _log = log;
        _wispPrefabField = AccessTools.Field(typeof(HeroWispLantern), "wispPrefab");
    }

    public void Spawn()
    {
        try
        {
            var hero = HeroController.instance;
            var prefab = ResolveWispPrefab();
            if (hero == null || prefab == null)
            {
                WarnOnce("hero or spirit flame prefab is missing");
                return;
            }
            var flame = UnityEngine.Object.Instantiate(prefab, hero.transform.position, hero.transform.rotation);
            UnityEngine.Object.Destroy(flame, 1f);
            _log.LogDebug("[SpiritFlame] blue wisp flame spawned at player.");
        }
        catch (Exception ex)
        {
            WarnOnce(ex.Message);
        }
    }

    private GameObject? ResolveWispPrefab()
    {
        try
        {
            var hero = HeroController.instance;
            if (hero != null && _wispPrefabField != null)
            {
                var lantern = hero.GetComponentInChildren<HeroWispLantern>();
                if (lantern != null && _wispPrefabField.GetValue(lantern) is GameObject wisp)
                {
                    _log.LogInfo("[SpiritFlame][probe] using HeroWispLantern.wispPrefab (E1).");
                    return wisp;
                }
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex.Message);
        }

        var fallback = Effects.LifebloodHealEffect;
        if (fallback != null)
        {
            _log.LogInfo("[SpiritFlame][probe] fallback Effects.LifebloodHealEffect.");
        }
        return fallback;
    }

    private void WarnOnce(string message)
    {
        if (_warned) return;
        _warned = true;
        _log.LogWarning($"[SpiritFlame] {message}");
    }
}
