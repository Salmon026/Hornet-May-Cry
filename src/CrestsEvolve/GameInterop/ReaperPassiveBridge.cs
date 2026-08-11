using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 收割者强攻（REA-060）补丁与纯逻辑驱动之间的静态桥。
/// 默认惰性值保证未接线时所有补丁按原版行为运行。
/// </summary>
public static class ReaperPassiveBridge
{
    /// <summary>强化前 4 秒丝球掉率覆盖窗口（强攻）。</summary>
    public static Func<bool> IsDropRateOverrideActive { get; set; } = () => false;

    /// <summary>强化期间自动收集丝球（强攻）。</summary>
    public static Func<bool> IsAutoCollectEnabled { get; set; } = () => false;

    /// <summary>丛刃充能剩余普攻次数（攻速 +30% 期间 > 0）。</summary>
    public static Func<int> SubBladeChargedAttacksRemaining { get; set; } = () => 0;

    public static bool IsDropRateWindowActive() => IsDropRateOverrideActive();

    public static bool IsSubBladeCharged() => SubBladeChargedAttacksRemaining() > 0;
}
