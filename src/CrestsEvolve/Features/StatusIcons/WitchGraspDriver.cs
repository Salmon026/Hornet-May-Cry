using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 女巫不灭之握（叠层版）：普攻命中 +1 层，每 3 秒 -1 层，普攻刷新衰减 CD；
/// 层数 >0 时下劈伤害 ×1.5（补丁）；满 4 层充能下一次普攻，仅伤害 ×1.3，
/// 命中后 +1 绿血并清层。仅换纹章、卸载 Ionia、死亡清零。
/// </summary>
public sealed class WitchGraspDriver : IDisposable
{
    public const string IconKey = "witch.cycle";
    public const string IconOwner = "witch";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly PassiveGate _gate;
    private readonly DecayingStackCounter _combo;
    private readonly Action<double> _onChargedHit;
    private readonly int _max;
    private bool _started;
    private bool _active;

    public WitchGraspDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        Action<double> onChargedHit,
        PassiveGate gate,
        int max = 4)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        _onChargedHit = onChargedHit ?? throw new ArgumentNullException(nameof(onChargedHit));
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _max = max;
        _combo = new DecayingStackCounter(clock, max, 3.0, 3.0);
        _combo.Changed += count =>
        {
            if (_active) _ledger.Set(IconKey, IconOwner, count);
        };
        _gate.ActiveChanged += OnGateChanged;
    }

    public int Layers => _combo.Count;

    public bool IsCharged => _combo.Count >= _max;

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
        if (!_started) return;
        if (!_active)
        {
            _combo.Clear();
            return;
        }
        _combo.Tick();
    }

    public void Dispose()
    {
        _started = false;
        _events.AttackResolved -= OnAttack;
        _events.PlayerDied -= OnLifecycleReset;
        _gate.ActiveChanged -= OnGateChanged;
        _combo.Clear();
    }

    private void OnAttack(AttackEvent e)
    {
        if (!_started || !_active) return;
        if (e.IsAdditionalDamage || e.Kind != AttackKind.Normal) return;

        if (IsCharged)
        {
            try
            {
                _onChargedHit(e.BaseDamage);
            }
            catch (Exception ex)
            {
                _log.LogWarning($"[WitchGrasp] charged hit action failed: {ex.Message}");
            }
            _combo.Clear();
            _log.LogDebug("[WitchGrasp] charged normal attack consumed; layers cleared.");
            return;
        }

        _combo.Add(1);
        _log.LogDebug($"[WitchGrasp] normal attack +1 layer ({Layers}/{_max}).");
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) _combo.Clear();
    }

    private void OnLifecycleReset() => _combo.Clear();
}
