using System;
using System.Collections.Generic;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 丝母被动（迁移自旧 SilkMotherCrestModule）：
/// 功能由被动提供，丝母纹章只作为门控。阶段升级/丝线护盾逻辑与旧实现一致。
/// 注：阶段升级入口暂无生产调用方；护盾结算已写，但伤害取消仍待玩家受伤通道接线。
/// </summary>
public sealed class SilkMotherPassive : IPassiveEffect
{
    private readonly bool _enabled;
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly Func<int, bool> _trySpendSilk;
    private readonly Func<int> _currentSilk;
    private readonly Action<int> _setTemporaryCharmOffset;
    private readonly SilkShieldPolicy _shield = new();
    private bool _started;
    private bool _active;
    private int _stage;

    public SilkMotherPassive(
        bool enabled,
        ManualLogSource log,
        GameEventHub events,
        PassiveGate gate,
        Func<int, bool> trySpendSilk,
        Func<int> currentSilk,
        Action<int> setTemporaryCharmOffset)
    {
        _enabled = enabled;
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        Gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _trySpendSilk = trySpendSilk ?? throw new ArgumentNullException(nameof(trySpendSilk));
        _currentSilk = currentSilk ?? throw new ArgumentNullException(nameof(currentSilk));
        _setTemporaryCharmOffset = setTemporaryCharmOffset ?? throw new ArgumentNullException(nameof(setTemporaryCharmOffset));
        Gate.ActiveChanged += OnGateChanged;
    }

    public string Key => "silk-mother";

    public PassiveGate Gate { get; }

    public IReadOnlyList<(string Key, string Owner)> Icons => Array.Empty<(string Key, string Owner)>();

    public int Stage => _stage;

    public void Start(string currentCrestId)
    {
        if (_started) return;
        _started = true;
        if (_enabled) _events.PlayerDamageBefore += OnDamageBefore;
        OnGateChanged(Gate.IsActive);
    }

    public void Tick(float deltaSeconds)
    {
    }

    public void Dispose()
    {
        if (!_started) return;
        _started = false;
        _events.PlayerDamageBefore -= OnDamageBefore;
        Gate.ActiveChanged -= OnGateChanged;
        Reset();
    }

    /// <summary>花 9 丝提升 1 阶段（原 MOT-006 逻辑，暂无生产调用方）。</summary>
    public bool TryIncreaseStage()
    {
        if (!_active || _stage >= 12) return false;
        if (!_trySpendSilk(9)) return false;
        _stage++;
        _setTemporaryCharmOffset(1);
        _log.LogDebug($"[SilkMother] stage increased to {_stage}.");
        return true;
    }

    private void OnDamageBefore(PlayerDamageEvent e)
    {
        if (!_active || _stage <= 0) return;
        var result = _shield.Resolve(e.MaskDamage, _currentSilk(), 3);
        if (result.SilkSpent > 0) _trySpendSilk(result.SilkSpent);
        if (result.ShouldExitEnhancement) Reset();
        // 伤害取消仍需接入玩家受伤通道（旧 MOT-002 未接线项，保持原状）。
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) Reset();
    }

    private void Reset()
    {
        _stage = 0;
        _setTemporaryCharmOffset(0);
    }
}
