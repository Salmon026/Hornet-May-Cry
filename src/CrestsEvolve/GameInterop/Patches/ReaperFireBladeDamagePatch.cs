using System;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// REA-004：从刃层数 >0 时，玩家近战命中伤害按攻击开始快照 ×(1+2×火刀Buff加成)。
/// 挂在公开 HealthManager.Hit Prefix（原生入口，模式参考 CharmsEvolve CriticalSlashSystem）。
/// 只作用于近战 AttackType（Nail/Generic/Heavy/SharpShadow），燃爆/法术不计入。
/// </summary>
public static class ReaperFireBladeDamagePatch
{
    public static void Prefix(ref HitInstance hitInstance)
    {
        if (!ReaperFireBladeBridge.IsActive()) return;
        var multiplier = ReaperFireBladeBridge.DamageMultiplier();
        if (multiplier <= 1.0) return;
        if (!hitInstance.IsHeroDamage) return;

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
