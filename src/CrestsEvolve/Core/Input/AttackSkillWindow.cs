using System;
using CrestsEvolve.Core.Time;

namespace CrestsEvolve.Core.Input;

/// <summary>
/// “攻击后窗口内按技能”判定（纯逻辑）。
/// 行为模式参考 CharmsEvolve CriticalSlashSystem 的蓄力斩完美窗口；本实现不复制其代码。
/// </summary>
public sealed class AttackSkillWindow
{
    private readonly IClock _clock;
    private readonly double _windowSeconds;
    private double? _attackTime;

    public AttackSkillWindow(IClock clock, double windowSeconds)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        if (windowSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(windowSeconds));
        _windowSeconds = windowSeconds;
    }

    public double WindowSeconds => _windowSeconds;
    public bool HasPendingAttack => _attackTime.HasValue;

    public void OnAttack() => _attackTime = _clock.Now;

    public bool TryConsumeSkill()
    {
        if (!_attackTime.HasValue) return false;

        var elapsed = _clock.Now - _attackTime.Value;
        _attackTime = null;
        return elapsed >= 0 && elapsed <= _windowSeconds;
    }

    /// <summary>
    /// 区间判定：命中 [minSeconds, maxSeconds] 才消费窗口。
    /// 未命中不消费，便于分层窗口（先精确后普通）依次尝试。
    /// </summary>
    public bool TryConsumeIn(double minSeconds, double maxSeconds)
    {
        if (!_attackTime.HasValue) return false;
        var elapsed = _clock.Now - _attackTime.Value;
        if (elapsed < minSeconds || elapsed > maxSeconds) return false;
        _attackTime = null;
        return true;
    }

    public void Clear() => _attackTime = null;

    public void Reset() => _attackTime = null;
}
