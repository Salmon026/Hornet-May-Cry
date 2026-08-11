using System;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// HUN-024：超级亡怒期间近战命中按已叠 BonusCount 固定加伤（每 6 次命中 +5，可无限叠）。
/// 挂在 HealthManager.Hit Prefix，只作用于玩家近战 AttackType。
/// </summary>
public static class HunterRageDamagePatch
{
    public static Func<bool> IsActive { get; set; } = () => false;
    public static Func<double> FlatDamageBonus { get; set; } = () => 0;

    public static void Prefix(ref HitInstance hitInstance)
    {
        if (!IsActive()) return;
        var bonus = FlatDamageBonus();
        if (bonus <= 0 || !hitInstance.IsHeroDamage) return;

        switch (hitInstance.AttackType)
        {
            case AttackTypes.Nail:
            case AttackTypes.Generic:
            case AttackTypes.Heavy:
            case AttackTypes.SharpShadow:
                hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt + bonus);
                break;
        }
    }
}
