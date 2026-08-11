using System;
using CrestsEvolve.Core.Time;

namespace CrestsEvolve.Core.State;

/// <summary>
/// 逐层递减计数器：Add 刷新首段衰减倒计时，到期后每 interval 秒 -1 层，直到 0。
/// </summary>
public sealed class DecayingStackCounter
{
    private readonly IClock _clock;
    private readonly int _max;
    private readonly double _firstDecayDelay;
    private readonly double _decayInterval;
    private int _count;
    private int _floor;
    private double? _nextDecayAt;

    public DecayingStackCounter(IClock clock, int max, double firstDecayDelay, double decayInterval)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        if (max <= 0) throw new ArgumentOutOfRangeException(nameof(max));
        if (firstDecayDelay <= 0) throw new ArgumentOutOfRangeException(nameof(firstDecayDelay));
        if (decayInterval <= 0) throw new ArgumentOutOfRangeException(nameof(decayInterval));
        _max = max;
        _firstDecayDelay = firstDecayDelay;
        _decayInterval = decayInterval;
    }

    public int Count => _count;
    public int Floor => _floor;

    public event Action<int>? Changed;
    public event Action<int>? ThresholdReached;

    public int Add(int amount = 1, params int[] thresholds)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        var previous = _count;
        _count = Math.Min(_max, _count + amount);
        _nextDecayAt = _clock.Now + _firstDecayDelay;
        RaiseThresholds(previous, thresholds);
        Changed?.Invoke(_count);
        return _count;
    }

    public void Tick()
    {
        var changed = false;
        while (_nextDecayAt.HasValue && _clock.Now >= _nextDecayAt.Value && _count > _floor)
        {
            _count--;
            _nextDecayAt = _count > _floor ? _nextDecayAt.Value + _decayInterval : (double?)null;
            changed = true;
        }
        if (changed) Changed?.Invoke(_count);
    }

    /// <summary>
    /// 设置最低层数（如猎手亡怒最低 6 层）。层数低于下限时立即抬升；
    /// 递减与消耗都不会低于下限。传 0 恢复普通行为。
    /// </summary>
    public void SetFloor(int floor)
    {
        if (floor < 0) throw new ArgumentOutOfRangeException(nameof(floor));
        var clamped = Math.Min(_max, floor);
        if (clamped == _floor && _count >= clamped) return;

        var oldFloor = _floor;
        _floor = clamped;
        if (clamped < oldFloor && _count == oldFloor)
        {
            // 层数恰好是旧下限（由下限抬升而来）：随下限一起下降，避免亡怒退出后残留假层数。
            _count = clamped;
        }
        if (_count < _floor)
        {
            _count = _floor;
            _nextDecayAt = _count > 0 ? _clock.Now + _firstDecayDelay : (double?)null;
        }
        else if (_count == _floor)
        {
            _nextDecayAt = null;
        }
        Changed?.Invoke(_count);
    }

    public void Clear()
    {
        if (_count == _floor)
        {
            _nextDecayAt = null;
            return;
        }
        _count = _floor;
        _nextDecayAt = null;
        Changed?.Invoke(_count);
    }

    /// <summary>直接扣减层数（如猎手受击 -2）；不刷新衰减倒计时，归零时停止后续衰减。</summary>
    public int Consume(int amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (_count == _floor) return _count;
        _count = Math.Max(_floor, _count - amount);
        if (_count == _floor) _nextDecayAt = null;
        Changed?.Invoke(_count);
        return _count;
    }

    private void RaiseThresholds(int previous, int[] thresholds)
    {
        foreach (var threshold in thresholds)
        {
            if (previous < threshold && _count >= threshold)
                ThresholdReached?.Invoke(threshold);
        }
    }
}
