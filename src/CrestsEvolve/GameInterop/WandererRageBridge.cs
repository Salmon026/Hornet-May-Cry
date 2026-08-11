using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 漫步者普通亡怒补丁与亡怒状态之间的静态桥。默认惰性值保证未接线时按原版运行。
/// </summary>
public static class WandererRageBridge
{
    public static Func<bool> IsActive { get; set; } = () => false;

    public static Func<double> DamageMultiplier { get; set; } = () => 1.0;
}
