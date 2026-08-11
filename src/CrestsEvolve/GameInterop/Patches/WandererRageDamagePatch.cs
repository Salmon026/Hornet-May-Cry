using System;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// WAN-020：漫步者普通亡怒期间，玩家近战/针刺伤害（Nail/Generic/Heavy/SharpShadow）×1.75。
/// 挂在 HealthManager.Hit Prefix，仅玩家伤害；工具/法术等不加成（用户确认仅针刺/近战）。
/// </summary>
public static class WandererRageDamagePatch
{
    public static void Prefix(ref HitInstance hitInstance)
    {
        if (!WandererRageBridge.IsActive()) return;
        var multiplier = WandererRageBridge.DamageMultiplier();
        if (multiplier <= 1.0 || !hitInstance.IsHeroDamage) return;

        switch (hitInstance.AttackType)
        {
            case AttackTypes.Nail:
            case AttackTypes.Generic:
            case AttackTypes.Heavy:
            case AttackTypes.SharpShadow:
                hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * multiplier);
                break;
        }
    }
}
