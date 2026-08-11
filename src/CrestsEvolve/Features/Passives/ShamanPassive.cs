using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 萨满被动效果：奥术彗星（10 秒正计时，满层技能命中召唤蓝火）+ 相位猛冲（法术击杀 → 8s 蜜酿倒计时）。
/// </summary>
public sealed class ShamanPassive : IPassiveEffect
{
    private readonly bool _enabled;
    private readonly ShamanArcaneCometDriver _arcaneComet;
    private readonly ShamanPhaseRushDriver _phaseRush;

    public ShamanPassive(
        bool enabled,
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        Action spawnSpiritFlame,
        Action grantBrew,
        PassiveGate gate,
        int max,
        int phaseMax)
    {
        _enabled = enabled;
        Gate = gate ?? throw new System.ArgumentNullException(nameof(gate));
        _arcaneComet = new ShamanArcaneCometDriver(log, events, ledger, clock, spawnSpiritFlame, gate, max);
        _phaseRush = new ShamanPhaseRushDriver(log, events, ledger, clock, gate, grantBrew, phaseMax);
    }

    public string Key => "shaman";
    public PassiveGate Gate { get; }
    public IReadOnlyList<(string Key, string Owner)> Icons => new[]
    {
        (ShamanArcaneCometDriver.IconKey, ShamanArcaneCometDriver.IconOwner),
        (ShamanPhaseRushDriver.IconKey, ShamanPhaseRushDriver.IconOwner),
    };
    public ShamanArcaneCometDriver ArcaneComet => _arcaneComet;

    public ShamanPhaseRushDriver PhaseRush => _phaseRush;

    public void Start(string currentCrestId)
    {
        if (!_enabled) return;
        _arcaneComet.Start();
        _phaseRush.Start(currentCrestId);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_enabled) return;
        _arcaneComet.Tick(deltaSeconds);
        _phaseRush.Tick(deltaSeconds);
    }

    public void Dispose()
    {
        _arcaneComet.Dispose();
        _phaseRush.Dispose();
    }
}
