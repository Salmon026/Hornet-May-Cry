using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 收割者被动效果：强攻 + 丛刃（火刀代码保留，0.46.0 起暂不接入 HUD/玩法，待后续启用）。
/// </summary>
public sealed class ReaperPassive : IPassiveEffect
{
    private readonly bool _enabled;
    private readonly ReaperStrongAttackDriver _strong;
    private readonly ReaperSubBladeDriver _subBlade;
    private readonly FireBladeDriver? _fireBlade;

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
        PassiveGate gate,
        Action<float>? addReaperDuration = null,
        Action? clearReaperDuration = null)
    {
        _enabled = enabled;
        Gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _strong = new ReaperStrongAttackDriver(
            log, events, ledger, gate, isReaperModeActive, reaperSecondsLeft, options.Strong, clock,
            addDuration: addReaperDuration, clearDuration: clearReaperDuration);
        _subBlade = new ReaperSubBladeDriver(
            log, events, ledger, clock, options.SubBlade, gate);
        // 火刀暂不启用（用户 2026-08-11：先不要出现，避免占位挤动丛刃 HUD）。
        // FireBladeDriver 代码保留在 Features/StatusIcons/FireBladeDriver.cs，后续按需恢复。
        _fireBlade = null;
    }

    public string Key => "reaper";
    public PassiveGate Gate { get; }
    public IReadOnlyList<(string Key, string Owner)> Icons => new[]
    {
        (ReaperStrongAttackDriver.IconKey, ReaperStrongAttackDriver.IconOwner),
        (ReaperSubBladeDriver.IconKey, ReaperSubBladeDriver.IconOwner),
    };

    public ReaperStrongAttackDriver Strong => _strong;

    public ReaperSubBladeDriver SubBlade => _subBlade;

    public FireBladeDriver? FireBlade => _fireBlade;

    public void Start(string currentCrestId)
    {
        if (!_enabled) return;
        _strong.Start();
        _subBlade.Start(currentCrestId);
        _fireBlade?.Start(currentCrestId);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_enabled) return;
        _strong.Tick(deltaSeconds);
        _subBlade.Tick(deltaSeconds);
        _fireBlade?.Tick(deltaSeconds);
    }

    public void Dispose()
    {
        _strong.Dispose();
        _subBlade.Dispose();
        _fireBlade?.Dispose();
    }
}
