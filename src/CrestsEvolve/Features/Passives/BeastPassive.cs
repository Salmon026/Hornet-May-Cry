using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 野兽被动效果：黑暗收割（强化剩余时间 + 击杀延长）+ 掠食者（10 秒正计时蓄力强化）。
/// </summary>
public sealed class BeastPassive : IPassiveEffect
{
    private readonly bool _enabled;
    private readonly BeastEnhancementDriver _driver;
    private readonly BeastPredatorDriver _predator;

    public BeastPassive(
        bool enabled,
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        Func<float> remainingSeconds,
        Action<float> addDuration,
        Action<double> predatorChargeHit,
        PassiveGate gate,
        int enhancementMax,
        int predatorMax)
    {
        _enabled = enabled;
        Gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _driver = new BeastEnhancementDriver(log, events, ledger, remainingSeconds, addDuration, gate, enhancementMax);
        _predator = new BeastPredatorDriver(log, events, ledger, clock, predatorChargeHit, gate, predatorMax);
    }

    public string Key => "beast";
    public PassiveGate Gate { get; }
    public IReadOnlyList<(string Key, string Owner)> Icons => new[]
    {
        (BeastEnhancementDriver.IconKey, BeastEnhancementDriver.IconOwner),
        (BeastPredatorDriver.IconKey, BeastPredatorDriver.IconOwner),
    };
    public BeastPredatorDriver Predator => _predator;

    public void Start(string currentCrestId)
    {
        if (!_enabled) return;
        _driver.Start();
        _predator.Start();
    }

    public void Tick(float deltaSeconds)
    {
        if (!_enabled) return;
        _driver.Tick();
        _predator.Tick(deltaSeconds);
    }

    public void Dispose()
    {
        _driver.Dispose();
        _predator.Dispose();
    }
}
