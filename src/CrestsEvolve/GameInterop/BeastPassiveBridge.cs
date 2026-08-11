using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 野兽被动补丁与纯逻辑驱动之间的静态桥。默认惰性值保证未接线时按原版运行。
/// </summary>
public static class BeastPassiveBridge
{
    public static Func<bool> IsEnhancementActive { get; set; } = () => false;

    public static Func<bool> IsDamageProtectActive { get; set; } = () => false;

    public static Func<bool> IsPredatorCharged { get; set; } = () => false;

    /// <summary>掠食者蓄力斩冲刺阶段无敌租约（U 近似，接线失败时按原版运行）。</summary>
    public static Action? AcquireChargeSlashInvulnerability { get; set; }
}
