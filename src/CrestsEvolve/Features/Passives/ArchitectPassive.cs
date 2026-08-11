using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 建筑师被动效果：先攻（10 秒正计时，满层攻击后获得等额碎片）+ 电刑（15 秒/伤害叠层，满层燃爆）。
/// </summary>
public sealed class ArchitectPassive : IPassiveEffect
{
    private readonly bool _enabled;
    private readonly ArchitectFirstStrikeDriver _firstStrike;
    private readonly ArchitectElectrocuteDriver _electrocute;

    public ArchitectPassive(
        bool enabled,
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        Action<int> onAttackHit,
        Func<double, bool> spawnElectrocuteExplosion,
        ArchitectOptions options,
        PassiveGate gate,
        int max)
    {
        _enabled = enabled;
        Gate = gate ?? throw new System.ArgumentNullException(nameof(gate));
        _firstStrike = new ArchitectFirstStrikeDriver(log, events, ledger, clock, onAttackHit, gate, max);
        _electrocute = new ArchitectElectrocuteDriver(
            log, events, ledger, clock, options.Electrocute, gate, spawnElectrocuteExplosion);
    }

    public string Key => "architect";
    public PassiveGate Gate { get; }
    public IReadOnlyList<(string Key, string Owner)> Icons => new[]
    {
        (ArchitectFirstStrikeDriver.IconKey, ArchitectFirstStrikeDriver.IconOwner),
        (ArchitectElectrocuteDriver.IconKey, ArchitectElectrocuteDriver.IconOwner),
    };
    public ArchitectFirstStrikeDriver FirstStrike => _firstStrike;

    public ArchitectElectrocuteDriver Electrocute => _electrocute;

    public void Start(string currentCrestId)
    {
        if (!_enabled) return;
        _firstStrike.Start();
        _electrocute.Start(currentCrestId);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_enabled) return;
        _firstStrike.Tick(deltaSeconds);
        _electrocute.Tick(deltaSeconds);
    }

    public void Dispose()
    {
        _firstStrike.Dispose();
        _electrocute.Dispose();
    }
}
