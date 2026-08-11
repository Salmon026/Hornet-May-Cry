using System;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 女巫余震：层数 >0 时冲刺（SharpShadow）伤害 ×1.5；
/// 下劈按命中 Source 名称启发式匹配（Down + Slash/Spike，U 待探针）。
/// </summary>
public static class WitchAftershockDamagePatch
{
    public const double DamageMultiplier = 1.5;

    public static void Prefix(ref HitInstance hitInstance)
    {
        if (WitchPassiveBridge.AftershockLayers() <= 0) return;
        if (!hitInstance.IsHeroDamage) return;

        if (hitInstance.AttackType == AttackTypes.SharpShadow)
        {
            hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * DamageMultiplier);
            return;
        }

        if (hitInstance.AttackType != AttackTypes.Nail && hitInstance.AttackType != AttackTypes.Generic) return;
        var sourceName = hitInstance.Source != null ? hitInstance.Source.name : string.Empty;
        if (sourceName.IndexOf("Down", StringComparison.OrdinalIgnoreCase) >= 0
            && (sourceName.IndexOf("Slash", StringComparison.OrdinalIgnoreCase) >= 0
                || sourceName.IndexOf("Spike", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * DamageMultiplier);
        }
    }
}
