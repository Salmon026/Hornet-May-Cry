using System;
using CrestsEvolve.Core.Time;

namespace CrestsEvolve.Core.UI;

public enum StatusIconCountDirection
{
    CountUp,
    CountDown
}

/// <summary>
/// 通用状态图标倒计时（纯逻辑）：每累计 1 秒增减 1 格。
/// HoldAtEnd=true 时到满/到底后保持，直到 Consume() 归零/回满。
/// </summary>
public sealed class StatusIconTimer
{
    private readonly StatusIconLedger _ledger;
    private readonly string _key;
    private readonly string _owner;
    private readonly int _max;
    private readonly StatusIconCountDirection _direction;
    private readonly bool _holdAtEnd;
    private readonly IClock _clock;
    private double _accumulator;
    private int _current;
    private bool _reached;

    public StatusIconTimer(
        StatusIconLedger ledger,
        StatusIconDefinition definition,
        StatusIconCountDirection direction,
        bool holdAtEnd,
        IClock clock,
        int initialCurrent = 0)
    {
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        _key = definition.Key;
        _owner = definition.Owner;
        _max = definition.MaxValue;
        _direction = direction;
        _holdAtEnd = holdAtEnd;
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _current = Math.Max(0, Math.Min(_max, initialCurrent));
        _ledger.Set(_key, _owner, _current);
    }

    public int Current => _current;
    public int Max => _max;
    public bool Reached => _reached;

    public void Tick(double deltaSeconds)
    {
        if (deltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        if (_reached && _holdAtEnd) return;

        _accumulator += deltaSeconds;
        while (_accumulator >= 1.0 && !_reached)
        {
            _accumulator -= 1.0;
            _current = _direction == StatusIconCountDirection.CountUp
                ? Math.Min(_max, _current + 1)
                : Math.Max(0, _current - 1);

            if (_current == 0 && _direction == StatusIconCountDirection.CountDown)
            {
                _reached = true;
                if (!_holdAtEnd) ResetCore();
            }
            else if (_current == _max && _direction == StatusIconCountDirection.CountUp)
            {
                _reached = true;
                if (!_holdAtEnd) ResetCore();
            }
        }

        _ledger.Set(_key, _owner, _current);
    }

    /// <summary>
    /// 被动被使用/状态重进：CountUp 归零，CountDown 回满。
    /// </summary>
    public void Consume()
    {
        ResetCore();
        _ledger.Set(_key, _owner, _current);
    }

    /// <summary>直接把当前值复位到 0（门控/死亡清理用），Reached 清 false 并同步账本。</summary>
    public void ResetToZero()
    {
        _accumulator = 0;
        _reached = false;
        _current = 0;
        _ledger.Set(_key, _owner, _current);
    }

    private void ResetCore()
    {
        _accumulator = 0;
        _reached = false;
        _current = _direction == StatusIconCountDirection.CountUp ? 0 : _max;
    }
}
