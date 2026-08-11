using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 建筑师先攻：10 秒正计时；满层后下一次攻击命中获得与伤害等额的碎片，随后清空。
/// </summary>
public sealed class ArchitectFirstStrikeDriver : IDisposable
{
    public const string IconKey = "architect.cycle";
    public const string IconOwner = "architect";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly PassiveGate _gate;
    private readonly StatusIconTimer _timer;
    private readonly Action<int> _onAttackHit;
    private bool _started;
    private bool _active;

    public ArchitectFirstStrikeDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        Action<int> onAttackHit,
        PassiveGate gate,
        int max = 10)
    {
        _log = log;
        _events = events;
        _onAttackHit = onAttackHit;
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
        _events.AttackResolved += OnAttack;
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
        _events.AttackResolved -= OnAttack;
        _events.PlayerDied -= OnLifecycleReset;
        _gate.ActiveChanged -= OnGateChanged;
        _timer.Consume();
    }

    private void OnAttack(AttackEvent e)
    {
        if (!_started || !_active) return;
        if (e.IsAdditionalDamage || !_timer.Reached) return;

        var shards = (int)e.BaseDamage;
        try
        {
            _onAttackHit(shards);
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[ArchitectFirstStrike] shard action failed: {ex.Message}");
        }
        _timer.Consume();
        _log.LogDebug($"[ArchitectFirstStrike] attack consumed; gained {shards} shards.");
    }

    private void OnLifecycleReset() => _timer.Consume();

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) OnLifecycleReset();
    }
}
