using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 收割者丛刃（新效果，REA-004~008/061 重定义）：每 10 秒获得 3/3 充能，
/// 充能期间攻速 +30%；每次普攻消耗 1 层，3 次后清空并重新计时。
/// 攻速加成由 ReaperSubBladeAttackSpeedPatch 消费本驱动状态。
/// </summary>
public sealed class ReaperSubBladeDriver : IDisposable
{
    public const string IconKey = "reaper.subblade";
    public const string IconOwner = "reaper-subblade";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly PassiveGate _gate;
    private readonly ReaperSubBladeOptions _options;
    private readonly IClock _clock;
    private bool _started;
    private bool _active;
    private int _charges;
    private double _readyAt;

    public ReaperSubBladeDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        ReaperSubBladeOptions options,
        PassiveGate gate)
    {
        _log = log;
        _events = events;
        _ledger = ledger;
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _options = options;
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _gate.ActiveChanged += OnGateChanged;
    }

    public int ChargedAttacksRemaining => _charges;

    /// <summary>门控引用（测试与外部桥接读取）。</summary>
    public PassiveGate Gate => _gate;

    public void Start(string currentCrestId)
    {
        if (_started) return;
        _started = true;
        _events.AttackResolved += OnAttack;
        _events.PlayerDied += OnLifecycleReset;
        _readyAt = _clock.Now + _options.CycleSeconds;
        OnGateChanged(_gate.IsActive);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_started) return;
        if (!_active || !_options.Enabled)
        {
            Reset("inactive");
            return;
        }

        if (_charges == 0 && _clock.Now >= _readyAt)
        {
            _charges = _options.ChargedAttackCount;
            SetIcon();
            _log.LogDebug($"[ReaperSubBlade] charged: {_charges} attacks at +{_options.AttackSpeedBonus:P0} attack speed.");
        }
    }

    public void Dispose()
    {
        _started = false;
        _events.AttackResolved -= OnAttack;
        _events.PlayerDied -= OnLifecycleReset;
        _gate.ActiveChanged -= OnGateChanged;
        Reset("driver disposed");
    }

    private void OnAttack(AttackEvent e)
    {
        if (!_started || !_active || !_options.Enabled) return;
        if (e.IsAdditionalDamage || e.Kind != AttackKind.Normal) return;
        if (_charges <= 0) return;

        _charges--;
        _ledger.Set(IconKey, IconOwner, _charges);
        _log.LogDebug($"[ReaperSubBlade] normal attack consumed 1 charge ({_charges} left).");
        if (_charges == 0)
        {
            _readyAt = _clock.Now + _options.CycleSeconds;
            _log.LogDebug("[ReaperSubBlade] charges exhausted; timer restarted.");
        }
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) Reset("gate closed");
    }

    private void OnLifecycleReset() => Reset("lifecycle reset");

    private void Reset(string reason)
    {
        var changed = _charges != 0;
        _charges = 0;
        _readyAt = _clock.Now + _options.CycleSeconds;
        SetIcon();
        if (changed)
        {
            _log.LogDebug($"[ReaperSubBlade] reset ({reason}).");
        }
    }

    private void SetIcon() => _ledger.Set(IconKey, IconOwner, _charges);
}
