using System;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// WAN-021：漫步者亡怒plus——超级亡怒期间按 BonusCount × 2% 补一次暴击判定
/// （作用域暂定近战/针刺 Nail/Generic/Heavy/SharpShadow，U 待探针）；
/// 已暴击不覆盖；总暴击率封顶 100%。
/// </summary>
public static class WandererSuperRageCritPatch
{
    /// <summary>可注入的随机数（0..1），默认 UnityEngine.Random，测试时可替换。</summary>
    public static Func<float> NextFloat { get; set; } = () => UnityEngine.Random.Range(0f, 1f);

    public static void Prefix(ref HitInstance hitInstance)
    {
        if (!WandererSuperRageBridge.IsActive()) return;
        if (!hitInstance.IsHeroDamage || hitInstance.CriticalHit) return;

        switch (hitInstance.AttackType)
        {
            case AttackTypes.Nail:
            case AttackTypes.Generic:
            case AttackTypes.Heavy:
            case AttackTypes.SharpShadow:
                break;
            default:
                return;
        }

        var chance = ComputeExtraCritChance(
            WandererSuperRageBridge.BonusCount(),
            WandererSuperRageBridge.CritPerBonus());
        if (chance <= 0.0) return;
        if (NextFloat() <= (float)chance)
        {
            hitInstance.CriticalHit = true;
        }
    }

    /// <summary>额外暴击率 = BonusCount × 每层增量，钳制到 [0,1]。</summary>
    public static double ComputeExtraCritChance(int bonusCount, double critPerBonus) =>
        Math.Clamp(bonusCount * critPerBonus, 0.0, 1.0);
}
