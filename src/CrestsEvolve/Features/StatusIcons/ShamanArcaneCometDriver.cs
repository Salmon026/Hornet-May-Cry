using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 萨满奥术彗星：10 秒正计时；满层后下一次技能伤害命中召唤蓝色灵火，随后清空。
/// </summary>
public sealed class ShamanArcaneCometDriver : IDisposable
{
    public const string IconKey = "shaman.cycle";
    public const string IconOwner = "shaman";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly PassiveGate _gate;
    private readonly StatusIconTimer _timer;
    private readonly Action _spawnSpiritFlame;
    private bool _started;
    private bool _active;

    public ShamanArcaneCometDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        Action spawnSpiritFlame,
        PassiveGate gate,
        int max = 10)
    {
        _log = log;
        _events = events;
        _spawnSpiritFlame = spawnSpiritFlame;
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _timer = new StatusIconTimer(
            ledger,
            new StatusIconDefinition(IconKey, IconOwner, max),
            StatusIconCountDirection.CountUp,
            holdAtEnd: true,
            clock);
        _gate.ActiveChanged += OnGateChanged;
    }

    public bool IsCharged => _timer.Reached;

    public void Start()
    {
        if (_started) return;
        _started = true;
        _events.EnemyDamageResolved += OnEnemyDamage;
        _events.PlayerDied += OnLifecycleReset;
        OnGateChanged(_gate.IsActive);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_active)
        {
            _timer.Consume();
            return;
        }
        _timer.Tick(deltaSeconds);
    }

    public void Dispose()
    {
        _started = false;
        _events.EnemyDamageResolved -= OnEnemyDamage;
        _events.PlayerDied -= OnLifecycleReset;
        _gate.ActiveChanged -= OnGateChanged;
        _timer.Consume();
    }

    private void OnEnemyDamage(AttackEvent e)
    {
        if (!_started || !_active) return;
        if (e.IsAdditionalDamage || !e.IsHeroDamage || e.Kind != AttackKind.Skill) return;
        if (!_timer.Reached) return;

        try
        {
            _spawnSpiritFlame();
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[ShamanArcaneComet] spirit flame spawn failed: {ex.Message}");
        }
        _timer.Consume();
        _log.LogDebug("[ShamanArcaneComet] skill hit consumed; blue flame summoned.");
    }

    private void OnLifecycleReset() => _timer.Consume();

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) OnLifecycleReset();
    }
}
