using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 萨满相位猛冲（SHA-016）：法术造成击杀后获得 8 秒跳蚤蜜酿，
/// 图标蓝 8/8 倒计时每秒 -1；再次法术击杀刷新到 8/8。
/// 门控关闭/死亡清零，坐椅/场景保持倒计时。
/// </summary>
public sealed class ShamanPhaseRushDriver : IDisposable
{
    public const string IconKey = "shaman.phase";
    public const string IconOwner = "shaman-phase";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly PassiveGate _gate;
    private readonly StatusIconTimer _timer;
    private readonly Action _grantBrew;
    private bool _started;
    private bool _active;

    public ShamanPhaseRushDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        PassiveGate gate,
        Action grantBrew,
        int max = 8)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _grantBrew = grantBrew ?? throw new ArgumentNullException(nameof(grantBrew));
        _timer = new StatusIconTimer(
            ledger,
            new StatusIconDefinition(IconKey, IconOwner, max),
            StatusIconCountDirection.CountDown,
            holdAtEnd: true,
            clock);
        _gate.ActiveChanged += OnGateChanged;
    }

    public PassiveGate Gate => _gate;

    public void Start(string currentCrestId)
    {
        if (_started) return;
        _started = true;
        _events.SpellKilled += OnSpellKilled;
        _events.PlayerDied += OnLifecycleReset;
        OnGateChanged(_gate.IsActive);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_started) return;
        if (!_active)
        {
            _timer.ResetToZero();
            return;
        }
        _timer.Tick(deltaSeconds);
    }

    public void Dispose()
    {
        _started = false;
        _events.SpellKilled -= OnSpellKilled;
        _events.PlayerDied -= OnLifecycleReset;
        _gate.ActiveChanged -= OnGateChanged;
        _timer.ResetToZero();
    }

    private void OnSpellKilled()
    {
        if (!_started || !_active) return;
        try
        {
            _grantBrew();
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[ShamanPhaseRush] brew grant failed: {ex.Message}");
        }
        _timer.Consume(); // CountDown 复位到满 8/8
        _log.LogDebug("[ShamanPhaseRush] spell kill; Flea Brew 8s + countdown 8/8.");
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) _timer.ResetToZero();
    }

    private void OnLifecycleReset() => _timer.ResetToZero();
}
