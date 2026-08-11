using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// Wanderer passive: stacking layers driven by WandererComboDriver.
/// </summary>
public sealed class WandererPassive : IPassiveEffect
{
    private readonly bool _enabled;

    public WandererPassive(
        bool enabled,
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        WandererEnhancementState enhancement,
        WandererPassiveOptions options,
        PassiveGate gate)
    {
        _enabled = enabled;
        Gate = gate ?? throw new ArgumentNullException(nameof(gate));
        Combo = new WandererComboDriver(log, events, ledger, clock, enhancement, options, gate);
    }

    public string Key => "wanderer";
    public PassiveGate Gate { get; }
    public IReadOnlyList<(string Key, string Owner)> Icons => new[]
    {
        (WandererComboDriver.IconKey, WandererComboDriver.IconOwner),
    };

    public WandererComboDriver Combo { get; }

    public void Start(string currentCrestId)
    {
        if (_enabled) Combo.Start(currentCrestId);
    }

    public void Tick(float deltaSeconds)
    {
        if (_enabled) Combo.Tick();
    }

    public void Dispose() => Combo.Dispose();
}
