using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 女巫缚丝链：缚丝治疗命中 → 链激活（下一次耗丝 >=9 降到 5）；
/// 缚丝完成但窗口内无治疗 → 判定未命中，返还部分丝线（默认 5，[待实测]）。
/// </summary>
public sealed class WitchBindDriver : IDisposable
{
    public const double ChainDurationSeconds = 3.0;
    public const double RefundDelaySeconds = 0.8;
    public const int RefundSilk = 5;
    public const int ChainCostSilk = 5;

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly IClock _clock;
    private readonly PassiveGate _gate;
    private readonly Func<string, HealSourceKind> _classify;
    private readonly Action<int> _addSilk;
    private bool _started;
    private bool _active;
    private bool _chainActive;
    private double _chainExpiresAt;
    private double? _refundAt;
    private bool _bindHealSinceBind;

    public WitchBindDriver(
        ManualLogSource log,
        GameEventHub events,
        IClock clock,
        Func<string, HealSourceKind> classify,
        Action<int> addSilk,
        PassiveGate gate)
    {
        _log = log;
        _events = events;
        _clock = clock;
        _classify = classify;
        _addSilk = addSilk;
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _gate.ActiveChanged += OnGateChanged;
    }

    public bool IsChainActive => _started && _active && _chainActive;

    public void Start(string currentCrestId)
    {
        if (_started) return;
        _started = true;
        _events.HealResolved += OnHealResolved;
        _events.BindCompleted += OnBindCompleted;
        _events.BenchRested += OnLifecycleReset;
        _events.PlayerDied += OnLifecycleReset;
        _events.SceneChanged += OnSceneChanged;
        OnGateChanged(_gate.IsActive);
    }

    public void Tick()
    {
        if (!_started) return;
        if (_chainActive && _clock.Now >= _chainExpiresAt)
        {
            _chainActive = false;
            _log.LogDebug("[WitchBind] bind chain expired.");
        }

        if (_refundAt.HasValue
            && _clock.Now >= _refundAt.Value
            && !_bindHealSinceBind)
        {
            _refundAt = null;
            if (_active)
            {
                _addSilk(RefundSilk);
                _log.LogDebug($"[WitchBind] bind missed; refunded {RefundSilk} silk.");
            }
        }
    }

    public void Dispose()
    {
        _started = false;
        _events.HealResolved -= OnHealResolved;
        _events.BindCompleted -= OnBindCompleted;
        _events.BenchRested -= OnLifecycleReset;
        _events.PlayerDied -= OnLifecycleReset;
        _events.SceneChanged -= OnSceneChanged;
        _gate.ActiveChanged -= OnGateChanged;
        Reset();
    }

    private void OnHealResolved(HealEvent e)
    {
        if (!_active) return;
        if (_classify(e.SourceTag) != HealSourceKind.Bind) return;

        _bindHealSinceBind = true;
        _refundAt = null;
        _chainActive = true;
        _chainExpiresAt = _clock.Now + ChainDurationSeconds;
        _log.LogDebug("[WitchBind] bind healed; chain active, next cost reduced to 5.");
    }

    private void OnBindCompleted()
    {
        if (!_active) return;
        _bindHealSinceBind = false;
        _refundAt = _clock.Now + RefundDelaySeconds;
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) Reset();
    }

    private void OnSceneChanged(string scene) => OnLifecycleReset();

    private void OnLifecycleReset() => Reset();

    private void Reset()
    {
        _chainActive = false;
        _refundAt = null;
        _bindHealSinceBind = false;
    }
}
