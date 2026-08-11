using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 收割者被动效果：强攻 + 丛刃 + 火刀（电刑已迁移至建筑师）。
/// </summary>
public sealed class ReaperPassive : IPassiveEffect
{
    private readonly bool _enabled;
    private readonly ReaperStrongAttackDriver _strong;
    private readonly ReaperSubBladeDriver _subBlade;
    private readonly FireBladeDriver _fireBlade;

    public ReaperPassive(
        bool enabled,
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        ReaperOptions options,
        Func<bool> isReaperModeActive,
        Func<float> reaperSecondsLeft,
        Func<string> currentCrestId,
        Func<double, bool> spawnSubBladeExplosion,
        Action? applyFireVisual,
        PassiveGate gate)
    {
        _enabled = enabled;
        Gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _strong = new ReaperStrongAttackDriver(
            log, events, ledger, gate, isReaperModeActive, reaperSecondsLeft, options.Strong, clock);
        _subBlade = new ReaperSubBladeDriver(
            log, events, ledger, clock, options.SubBlade, gate);
        _fireBlade = new FireBladeDriver(
            log, events, ledger, clock, options.FireBlade, gate, spawnSubBladeExplosion, applyFireVisual);
    }

    public string Key => "reaper";
    public PassiveGate Gate { get; }
    public IReadOnlyList<(string Key, string Owner)> Icons => new[]
    {
        (ReaperStrongAttackDriver.IconKey, ReaperStrongAttackDriver.IconOwner),
        (ReaperSubBladeDriver.IconKey, ReaperSubBladeDriver.IconOwner),
        (FireBladeDriver.IconKey, FireBladeDriver.IconOwner),
    };

    public ReaperStrongAttackDriver Strong => _strong;

    public ReaperSubBladeDriver SubBlade => _subBlade;

    public FireBladeDriver FireBlade => _fireBlade;

    public void Start(string currentCrestId)
    {
        if (!_enabled) return;
        _strong.Start();
        _subBlade.Start(currentCrestId);
        _fireBlade.Start(currentCrestId);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_enabled) return;
        _strong.Tick(deltaSeconds);
        _subBlade.Tick(deltaSeconds);
        _fireBlade.Tick(deltaSeconds);
    }

    public void Dispose()
    {
        _strong.Dispose();
        _subBlade.Dispose();
        _fireBlade.Dispose();
    }
}
