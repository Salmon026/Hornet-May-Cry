using System;

namespace CrestsEvolve.Core.Health;

/// <summary>
/// 野兽强化期回血配额（BEA-003 支撑）。
/// 配额=0 表示关闭追踪（未验证）；蓄力攻击不消耗配额。
/// </summary>
public sealed class BeastEnhancementHealTracker
{
    public BeastEnhancementHealTracker(int maxHealDuringEnhancement)
    {
        if (maxHealDuringEnhancement < 0)
            throw new ArgumentOutOfRangeException(nameof(maxHealDuringEnhancement));
        MaxHeal = maxHealDuringEnhancement;
        Remaining = MaxHeal;
    }

    public int MaxHeal { get; }
    public int Remaining { get; private set; }
    public bool QuotaTrackingEnabled => MaxHeal > 0;
    public bool IsExhausted => QuotaTrackingEnabled && Remaining <= 0;

    public bool TryConsumeNormal(int healAmount)
    {
        if (healAmount <= 0) return true;
        if (!QuotaTrackingEnabled) return true;
        if (IsExhausted) return false;
        Remaining = Math.Max(0, Remaining - healAmount);
        return true;
    }

    public void Reset() => Remaining = MaxHeal;
}
