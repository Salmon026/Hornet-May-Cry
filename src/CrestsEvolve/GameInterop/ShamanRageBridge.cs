using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 萨满普通亡怒（SHA-020/021）静态桥：剑气回丝 + 剑气/蓄力斩暴击。
/// </summary>
public static class ShamanRageBridge
{
    public static Func<bool> IsActive { get; set; } = () => false;

    public static Func<double> CritChance { get; set; } = () => 0.1;

    public static Func<int> WaveSilkPerHit { get; set; } = () => 1;

    /// <summary>萨满亡怒plus（超级亡怒）激活。</summary>
    public static Func<bool> IsSuperRageActive { get; set; } = () => false;
}
