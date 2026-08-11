using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 建筑师电刑（ARC-051，由收割者电刑迁移改写）：
/// 每 15 秒基础 +1 层；任意非追加玩家伤害每次 +1 层；
/// 满 3 层后下一次非追加玩家伤害命中触发玩家周围燃爆并清空层数。
/// </summary>
public sealed class ArchitectElectrocuteDriver : IDisposable
{
    public const string IconKey = "architect.charge";
    public const string IconOwner = "architect-electrocute";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly IClock _clock;
    private readonly PassiveGate _gate;
    private readonly ArchitectElectrocuteOptions _options;
    private readonly Func<double, bool> _spawnExplosion;
    private double _baseReadyAt;
    private bool _baseReady;
    private bool _started;
    private bool _active;

    public ArchitectElectrocuteDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        ArchitectElectrocuteOptions options,
        PassiveGate gate,
        Func<double, bool> spawnExplosion)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _spawnExplosion = spawnExplosion ?? throw new ArgumentNullException(nameof(spawnExplosion));
        _gate.ActiveChanged += OnGateChanged;
    }

    public PassiveGate Gate => _gate;

    public void Start(string currentCrestId)
    {
        if (_started) return;
        _started = true;
        _events.EnemyDamageResolved += OnDamage;
        _events.PlayerDied += OnLifecycleReset;
        RestartBase();
        OnGateChanged(_gate.IsActive);
    }

    public void Tick(double deltaSeconds)
    {
        if (!Active()) return;
        if (_baseReady) return;
        if (_clock.Now < _baseReadyAt) return;
        _baseReady = true;
        if (Current() < _options.MaxLayers)
        {
            _ledger.Add(IconKey, IconOwner, 1);
            _log.LogDebug($"[ArchitectElectrocute] base charge ready ({Current()}/{_options.MaxLayers}).");
        }
    }

    public void Dispose()
    {
        _started = false;
        _events.EnemyDamageResolved -= OnDamage;
        _events.PlayerDied -= OnLifecycleReset;
        _gate.ActiveChanged -= OnGateChanged;
    }

    private void OnDamage(AttackEvent e)
    {
        if (!Active()) return;
        if (e.IsAdditionalDamage || !e.IsHeroDamage) return;

        if (Current() >= _options.MaxLayers)
        {
            TriggerExplosion(e.BaseDamage);
            return;
        }

        _ledger.Add(IconKey, IconOwner, 1);
        _log.LogDebug($"[ArchitectElectrocute] damage +1 layer ({Current()}/{_options.MaxLayers}).");
    }

    private void TriggerExplosion(double baseDamage)
    {
        var damage = baseDamage * _options.ExplosionDamageMultiplier;
        var ok = false;
        try
        {
            ok = _spawnExplosion(damage);
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[ArchitectElectrocute] explosion spawn threw: {ex.Message}");
        }
        _log.LogDebug($"[ArchitectElectrocute] triggered: damage={damage}, spawned={ok}; clearing layers.");
        Clear("electrocute triggered");
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) Clear("gate closed");
    }

    private void OnLifecycleReset() => Clear("lifecycle reset");

    private void Clear(string reason)
    {
        _ledger.Set(IconKey, IconOwner, 0);
        RestartBase();
        _log.LogDebug($"[ArchitectElectrocute] cleared ({reason}).");
    }

    private void RestartBase()
    {
        _baseReady = false;
        _baseReadyAt = _clock.Now + _options.ChargeDelaySeconds;
    }

    private bool Active() => _started && _active && _options.Enabled;

    private int Current()
    {
        foreach (var icon in _ledger.Snapshot().Icons)
        {
            if (icon.Key == IconKey) return icon.Current;
        }
        return 0;
    }
}
