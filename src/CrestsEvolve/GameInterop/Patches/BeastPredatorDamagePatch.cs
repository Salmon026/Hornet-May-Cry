using System;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 野兽掠食者：满层后下一次蓄力攻击（AttackTypes.Heavy）伤害 ×1.2。
/// 挂在公开 HealthManager.Hit Prefix。
/// </summary>
public static class BeastPredatorDamagePatch
{
    public const double DamageMultiplier = 1.2;

    public static void Prefix(ref HitInstance hitInstance)
    {
        if (!BeastPassiveBridge.IsPredatorCharged()) return;
        if (!hitInstance.IsHeroDamage || hitInstance.AttackType != AttackTypes.Heavy) return;
        hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * DamageMultiplier);
    }
}
