using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using System;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 猎手被动效果（连击递减 + HUD 图标）。
/// </summary>
public sealed class HunterPassive : IPassiveEffect
{
    private readonly bool _enabled;

    public HunterPassive(
        bool enabled,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        PassiveGate gate)
    {
        _enabled = enabled;
        Gate = gate ?? throw new ArgumentNullException(nameof(gate));
        Combo = new HunterComboDriver(events, ledger, clock, gate);
    }

    public string Key => "hunter";
    public PassiveGate Gate { get; }
    public IReadOnlyList<(string Key, string Owner)> Icons => new[]
    {
        (HunterComboDriver.IconKey, HunterComboDriver.IconOwner),
    };
    public HunterComboDriver Combo { get; }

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
