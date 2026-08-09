using System;
using CrestsEvolve.Core.Time;

namespace CrestsEvolve.Core.Buffs;

public enum BuffKind
{
    Fire,
    Poison,
    Meade,
}

/// <summary>
/// 火刀/毒刀/蜜酿类 Buff：时长、层数、过期、消耗（可测试，时钟注入）。
/// </summary>
public sealed class BuffState
{
    private readonly IClock _clock;
    private readonly int _maxStacks;
    private readonly double _durationSeconds;
    private double _expiresAt;

    public BuffState(BuffKind kind, int maxStacks, double durationSeconds, IClock clock)
    {
        if (maxStacks <= 0) throw new ArgumentOutOfRangeException(nameof(maxStacks));
        if (durationSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        Kind = kind;
        _maxStacks = maxStacks;
        _durationSeconds = durationSeconds;
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public BuffKind Kind { get; }
    public int Stacks { get; private set; }
    public bool IsActive => Stacks > 0 && RemainingSeconds > 0;
    public double RemainingSeconds => Stacks == 0 ? 0 : Math.Max(0, _expiresAt - _clock.Now);

    public void Add(int stacks = 1, bool refreshDuration = true)
    {
        if (stacks <= 0) return;
        Tick();
        Stacks = Math.Min(_maxStacks, Stacks + stacks);
        if (refreshDuration && Stacks > 0) _expiresAt = _clock.Now + _durationSeconds;
    }

    public bool Consume(int stacks = 1)
    {
        if (stacks <= 0 || !IsActive) return false;
        Stacks = Math.Max(0, Stacks - stacks);
        if (Stacks == 0) _expiresAt = 0;
        return true;
    }

    public void Tick()
    {
        if (Stacks == 0 || _clock.Now < _expiresAt) return;
        Stacks = 0;
        _expiresAt = 0;
    }

    public void Clear()
    {
        Stacks = 0;
        _expiresAt = 0;
    }
}
