using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 野兽掠食者（Predator）：10 秒正计时，满 10 后下一次蓄力攻击触发
/// 伤害加成/突进无敌/回血（由注入动作完成），随后清空计时。
/// </summary>
public sealed class BeastPredatorDriver : IDisposable
{
    public const string IconKey = "beast.predator";
    public const string IconOwner = "beast-predator";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly PassiveGate _gate;
    private readonly StatusIconTimer _timer;
    private readonly Action<double> _onChargedHit;
    private bool _started;
    private bool _active;

    public BeastPredatorDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        Action<double> onChargedHit,
        PassiveGate gate,
        int max = 10)
    {
        _log = log;
        _events = events;
        _onChargedHit = onChargedHit;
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

    /// <summary>门控引用（测试与外部桥接读取）。</summary>
    public PassiveGate Gate => _gate;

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
        if (e.IsAdditionalDamage || e.Kind != AttackKind.Charge) return;
        if (!_timer.Reached) return;

        try
        {
            _onChargedHit(e.BaseDamage);
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[BeastPredator] charged hit action failed: {ex.Message}");
        }
        _timer.Consume();
        _log.LogDebug("[BeastPredator] charge attack consumed; timer cleared.");
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) OnLifecycleReset();
    }

    private void OnLifecycleReset() => _timer.Consume();
}
