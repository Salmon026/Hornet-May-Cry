using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using System;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 女巫被动：不灭之握（普攻叠层/衰减/充能）+ 迅捷步伐（冲刺叠层/无敌/满层奖励）+ 缚丝链。
/// 余震代码保留但不再接入女巫（待分配给其他纹章）。
/// </summary>
public sealed class WitchPassive : IPassiveEffect
{
    private readonly bool _enabled;
    private readonly WitchGraspDriver _grasp;
    private readonly WitchSwiftDriver _swift;

    public WitchPassive(
        bool enabled,
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        Func<string, HealSourceKind> classifyHeal,
        Action<double> graspHit,
        Action swiftTrigger,
        Action<int> addSilk,
        Func<bool> isDashSprintActive,
        Action acquireDashInvulnerability,
        PassiveGate gate,
        int cycleMax,
        int swiftMax)
    {
        _enabled = enabled;
        Gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _grasp = new WitchGraspDriver(log, events, ledger, clock, graspHit, gate, cycleMax);
        _swift = new WitchSwiftDriver(
            log, events, ledger, gate, isDashSprintActive, acquireDashInvulnerability, swiftTrigger);
        Bind = new WitchBindDriver(log, events, clock, classifyHeal, addSilk, gate);
    }

    public string Key => "witch";

    public PassiveGate Gate { get; }

    public IReadOnlyList<(string Key, string Owner)> Icons => new[]
    {
        (WitchGraspDriver.IconKey, WitchGraspDriver.IconOwner),
        (WitchSwiftDriver.IconKey, WitchSwiftDriver.IconOwner),
    };

    public WitchGraspDriver Grasp => _grasp;

    public WitchSwiftDriver Swift => _swift;

    public WitchBindDriver Bind { get; }

    public void Start(string currentCrestId)
    {
        if (!_enabled) return;
        _grasp.Start();
        _swift.Start(currentCrestId);
        Bind.Start(currentCrestId);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_enabled) return;
        _grasp.Tick(deltaSeconds);
        _swift.Tick(deltaSeconds);
        Bind.Tick();
    }

    public void Dispose()
    {
        _grasp.Dispose();
        _swift.Dispose();
        Bind.Dispose();
    }
}
