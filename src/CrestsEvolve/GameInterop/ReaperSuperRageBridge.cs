using System;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 收割者亡怒plus（REA-022/024/025）静态桥：暴击燃爆、每个怪物第一刀必暴、缚丝充能下一击必暴。
/// 默认惰性值保证未接线时按原版运行。
/// </summary>
public static class ReaperSuperRageBridge
{
    public static Func<bool> IsActive { get; set; } = () => false;

    /// <summary>燃爆伤害 = 该次暴击最终伤害 × 倍率（REA-024，默认 1.0 [待实测]）。</summary>
    public static Func<double> ExplosionDamageMultiplier { get; set; } = () => 1.0;

    /// <summary>燃爆半径（REA-024，默认 3.0 [待实测]）。</summary>
    public static Func<float> ExplosionRadius { get; set; } = () => 3f;

    /// <summary>在指定位置生成玩家燃爆；未接线或失败返回 false。</summary>
    public static Func<double, float, Vector3, bool> SpawnExplosionAt { get; set; } =
        (_, _, _) => false;
}
