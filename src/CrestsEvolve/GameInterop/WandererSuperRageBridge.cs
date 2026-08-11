using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 漫步者亡怒plus（WAN-021/022）静态桥：每 6 次命中 +2% 暴击率（可无限叠、封顶 100%）。
/// 默认惰性值保证未接线时按原版运行。
/// </summary>
public static class WandererSuperRageBridge
{
    public static Func<bool> IsActive { get; set; } = () => false;

    /// <summary>当前超级亡怒已叠 BonusCount（来自 RageSnapshot）。</summary>
    public static Func<int> BonusCount { get; set; } = () => 0;

    /// <summary>每个 Bonus 的暴击率增量（WAN-021，默认 2%）。</summary>
    public static Func<double> CritPerBonus { get; set; } = () => 0.02;
}
