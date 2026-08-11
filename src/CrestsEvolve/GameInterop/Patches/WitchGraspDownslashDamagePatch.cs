using System;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 不灭之握：层数 >0 时下劈伤害 ×1.5。
/// 下劈按命中 Source 名称启发式匹配（Down + Slash/Spike，U 待探针，沿用原余震判定）。
/// </summary>
public static class WitchGraspDownslashDamagePatch
{
    public const double DamageMultiplier = 1.5;

    public static void Prefix(ref HitInstance hitInstance)
    {
        if (WitchPassiveBridge.GraspLayers() <= 0) return;
        if (!hitInstance.IsHeroDamage) return;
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
