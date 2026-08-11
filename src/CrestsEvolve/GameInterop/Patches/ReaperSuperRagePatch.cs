using System;
using System.Collections.Generic;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// REA-024/025：收割者亡怒plus——
/// Prefix 对本次超级亡怒中尚未命中过的敌人实例强制暴击（Explosion 跳过，防燃爆链）；
/// Postfix 在玩家暴击命中（非 Explosion）时于敌人位置生成燃爆。
/// 未激活时清空已命中集合（非激活即清模式，同 WitchRageDashPatch）。
/// </summary>
public static class ReaperSuperRagePatch
{
    private static readonly HashSet<HealthManager> FirstHitThisRage = new();

    public static void Prefix(HealthManager __instance, ref HitInstance hitInstance)
    {
        if (!ReaperSuperRageBridge.IsActive())
        {
            FirstHitThisRage.Clear();
            return;
        }

        if (!hitInstance.IsHeroDamage || hitInstance.CriticalHit) return;
        if (hitInstance.AttackType == AttackTypes.Explosion) return;
        if (__instance != null && FirstHitThisRage.Add(__instance))
        {
            hitInstance.CriticalHit = true;
        }
    }

    public static void Postfix(HealthManager __instance, HitInstance hitInstance)
    {
        if (!ReaperSuperRageBridge.IsActive()) return;
        if (!hitInstance.IsHeroDamage || !hitInstance.CriticalHit) return;
        if (hitInstance.AttackType == AttackTypes.Explosion) return;
        if (__instance == null || __instance.transform == null) return;

        var damage = hitInstance.DamageDealt * ReaperSuperRageBridge.ExplosionDamageMultiplier();
        var radius = ReaperSuperRageBridge.ExplosionRadius();
        ReaperSuperRageBridge.SpawnExplosionAt(damage, radius, __instance.transform.position);
    }
}
