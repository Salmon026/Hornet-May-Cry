using System;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 女巫不灭之握：满层后普攻（Nail/Generic）伤害 ×1.3。
/// </summary>
public static class WitchGraspDamagePatch
{
    public const double DamageMultiplier = 1.3;

    public static void Prefix(ref HitInstance hitInstance)
    {
        if (!WitchPassiveBridge.IsGraspCharged()) return;
        if (!hitInstance.IsHeroDamage) return;
        if (hitInstance.AttackType != AttackTypes.Nail && hitInstance.AttackType != AttackTypes.Generic) return;
        hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * DamageMultiplier);
    }
}
