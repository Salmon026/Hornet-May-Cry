using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 女巫迅捷步伐（黄 10/10）：每次冲刺 +1 层；层数为偶数且 >0 时该次冲刺获得无敌；
/// 长按冲刺跑每 0.8 秒 +1 层；满 10 层后下一次任意攻击命中触发 +1 绿血 + 3 秒跳蚤蜜酿并清层。
/// 仅换纹章、卸载 Ionia、死亡清零。
/// </summary>
public sealed class WitchSwiftDriver : IDisposable
{
    public const string IconKey = "witch.swift";
    public const string IconOwner = "witch-swift";

    private const int MaxLayers = 10;
    private const double HoldStepSeconds = 0.8;

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly PassiveGate _gate;
    private readonly Func<bool> _isDashSprintActive;
    private readonly Action _acquireDashInvulnerability;
    private readonly Action _onSwiftTrigger;
    private bool _started;
    private bool _active;
    private int _layers;
    private double _holdAccumulator;

    public WitchSwiftDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        PassiveGate gate,
        Func<bool> isDashSprintActive,
        Action acquireDashInvulnerability,
        Action onSwiftTrigger)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _isDashSprintActive = isDashSprintActive ?? throw new ArgumentNullException(nameof(isDashSprintActive));
        _acquireDashInvulnerability = acquireDashInvulnerability ?? throw new ArgumentNullException(nameof(acquireDashInvulnerability));
        _onSwiftTrigger = onSwiftTrigger ?? throw new ArgumentNullException(nameof(onSwiftTrigger));
        _gate.ActiveChanged += OnGateChanged;
    }

    public int Layers => _layers;

    /// <summary>门控引用（测试与外部桥接读取）。</summary>
    public PassiveGate Gate => _gate;

    public void Start(string currentCrestId)
    {
        if (_started) return;
        _started = true;
        _events.DashStarted += OnDashStarted;
        _events.AttackResolved += OnAttack;
        _events.PlayerDied += OnLifecycleReset;
        OnGateChanged(_gate.IsActive);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_started) return;
        if (!_active)
        {
            Reset();
            return;
        }

        if (_isDashSprintActive())
        {
            _holdAccumulator += deltaSeconds;
            while (_holdAccumulator >= HoldStepSeconds)
            {
                _holdAccumulator -= HoldStepSeconds;
                AddLayers(1);
            }
        }
        else
        {
            _holdAccumulator = 0;
        }
    }

    public void Dispose()
    {
        _started = false;
        _events.DashStarted -= OnDashStarted;
        _events.AttackResolved -= OnAttack;
        _events.PlayerDied -= OnLifecycleReset;
        _gate.ActiveChanged -= OnGateChanged;
        Reset();
    }

    private void OnDashStarted()
    {
        if (!_started || !_active) return;
        AddLayers(1);
        if (_layers > 0 && _layers % 2 == 0)
        {
            try
            {
                _acquireDashInvulnerability();
                _log.LogDebug($"[WitchSwift] dash invulnerability granted (layers={_layers}).");
            }
            catch (Exception ex)
            {
                _log.LogWarning($"[WitchSwift] dash invulnerability failed: {ex.Message}");
            }
        }
    }

    private void OnAttack(AttackEvent e)
    {
        if (!_started || !_active) return;
        if (e.IsAdditionalDamage || _layers < MaxLayers) return;

        try
        {
            _onSwiftTrigger();
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[WitchSwift] full-charge trigger failed: {ex.Message}");
        }
        _layers = 0;
        _holdAccumulator = 0;
        SetIcon();
        _log.LogDebug("[WitchSwift] full charge consumed; green blood + Flea Brew granted; layers cleared.");
    }

    private void AddLayers(int amount)
    {
        _layers = Math.Min(MaxLayers, _layers + amount);
        SetIcon();
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) Reset();
    }

    private void OnLifecycleReset() => Reset();

    private void Reset()
    {
        var changed = _layers != 0 || _holdAccumulator != 0;
        _layers = 0;
        _holdAccumulator = 0;
        SetIcon();
        if (changed)
        {
            _log.LogDebug("[WitchSwift] reset.");
        }
    }

    private void SetIcon() => _ledger.Set(IconKey, IconOwner, _layers);
}
