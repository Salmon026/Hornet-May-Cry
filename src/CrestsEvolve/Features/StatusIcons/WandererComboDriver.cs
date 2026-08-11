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
/// Wanderer passive layers (WAN-001/002/003): every non-spell player damage segment adds
/// one layer, except cross-stitch (Skill + enemy.damage.Spell proxy) which still counts
/// (charge = 5 segments, cross-stitch = 4 segments per user spec 2026-08-11);
/// 6s without damage decays one layer, then one every 6s. Only gate-close (crest switch /
/// Ionia unequip) and death reset; heal/bench/scene do not reset. Taking damage does not
/// interrupt. Max layers drive WandererEnhancementState (range +25% at 6 layers, harp/crit
/// state via IsWandererLucky).
/// </summary>
public sealed class WandererComboDriver : IDisposable
{
    public const string IconKey = "wanderer.combo";
    public const string IconOwner = "wanderer";

    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly PassiveGate _gate;
    private readonly DecayingStackCounter _combo;
    private readonly WandererEnhancementState _enhancement;
    private readonly bool _resetOnDamage;
    private bool _active;

    public WandererComboDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        WandererEnhancementState enhancement,
        WandererPassiveOptions options,
        PassiveGate gate)
    {
        _events = events;
        _ledger = ledger;
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _enhancement = enhancement;
        _resetOnDamage = options.ResetOnDamage;
        _combo = new DecayingStackCounter(
            clock,
            options.MaxLayers,
            options.DecayFirstDelaySeconds,
            options.DecayIntervalSeconds);
        _combo.Changed += count =>
        {
            if (_active) _ledger.Set(IconKey, IconOwner, count);
            _enhancement.Set(IsActiveForEffects() && count >= options.MaxLayers);
        };
        _gate.ActiveChanged += OnGateChanged;
    }

    public int LayerCount => _combo.Count;

    public void Start(string currentCrestId)
    {
        _events.EnemyDamageResolved += OnEnemyDamageResolved;
        _events.PlayerDamageAfter += OnDamaged;
        _events.PlayerDied += OnLifecycleReset;
        OnGateChanged(_gate.IsActive);
    }

    public void Tick() => _combo.Tick();

    public void Dispose()
    {
        _events.EnemyDamageResolved -= OnEnemyDamageResolved;
        _events.PlayerDamageAfter -= OnDamaged;
        _events.PlayerDied -= OnLifecycleReset;
        _gate.ActiveChanged -= OnGateChanged;
        _combo.Clear();
        _enhancement.Set(false);
    }

    private bool IsActiveForEffects() => _active;

    private void OnEnemyDamageResolved(AttackEvent e)
    {
        if (!_active || !e.IsHeroDamage) return;
        if (IsSpell(e) && !IsCrossStitch(e)) return;
        _combo.Add(1);
    }

    private static bool IsSpell(AttackEvent e) =>
        string.Equals(e.SourceTag, "enemy.damage.Spell", StringComparison.OrdinalIgnoreCase);

    private static bool IsCrossStitch(AttackEvent e) =>
        e.Kind == AttackKind.Skill && IsSpell(e);

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) ResetCombo();
    }

    private void OnDamaged(PlayerDamageEvent e)
    {
        if (!_active) return;
        if (_resetOnDamage && !e.Cancelled) ResetCombo();
    }

    private void OnLifecycleReset() => ResetCombo();

    private void ResetCombo()
    {
        _combo.Clear();
        _ledger.Set(IconKey, IconOwner, 0);
        _enhancement.Set(false);
    }
}
