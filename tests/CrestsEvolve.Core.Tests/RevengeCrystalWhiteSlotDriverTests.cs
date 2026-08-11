using System;
using System.Collections.Generic;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Features.Tools;
using CrestsEvolve.Features.Tools.Blue;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class RevengeCrystalWhiteSlotDriverTests
{
    private static (GameEventHub Events, RevengeCrystalWhiteSlotDriver Driver, List<int> Spawns) Create(
        bool inWhiteSlot = true,
        bool effectEnabled = true,
        Func<string, HealSourceKind>? classify = null)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var spawns = new List<int>();
        var driver = new RevengeCrystalWhiteSlotDriver(
            log,
            events,
            classify ?? (tag => string.Equals(tag, "heal.bind", StringComparison.OrdinalIgnoreCase)
                ? HealSourceKind.Bind
                : HealSourceKind.Unknown),
            _ => inWhiteSlot,
            _ => new ToolEffectSpec(RevengeWhiteOnHeal: effectEnabled),
            spawns.Add);
        driver.Start();
        return (events, driver, spawns);
    }

    [Fact]
    public void BindHeal_WhiteSlot_SpawnsOne()
    {
        var (events, driver, spawns) = Create();

        events.PublishResolved(new HealEvent(2, 2, "heal.bind"));

        Assert.Single(spawns);
        Assert.Equal(1, spawns[0]);
        driver.Dispose();
    }

    [Fact]
    public void NotInWhiteSlot_DoesNotSpawn()
    {
        var (events, driver, spawns) = Create(inWhiteSlot: false);

        events.PublishResolved(new HealEvent(2, 2, "heal.bind"));

        Assert.Empty(spawns);
        driver.Dispose();
    }

    [Fact]
    public void EffectDisabled_DoesNotSpawn()
    {
        var (events, driver, spawns) = Create(effectEnabled: false);

        events.PublishResolved(new HealEvent(2, 2, "heal.bind"));

        Assert.Empty(spawns);
        driver.Dispose();
    }

    [Fact]
    public void ZeroApplied_SpawnsWhenBindRequested()
    {
        var (events, driver, spawns) = Create();

        events.PublishResolved(new HealEvent(2, 0, "heal.bind"));

        Assert.Single(spawns);
        Assert.Equal(1, spawns[0]);
        driver.Dispose();
    }

    [Fact]
    public void ZeroRequested_DoesNotSpawn()
    {
        var (events, driver, spawns) = Create();

        events.PublishResolved(new HealEvent(0, 0, "heal.bind"));

        Assert.Empty(spawns);
        driver.Dispose();
    }

    [Fact]
    public void NonBindHeal_DoesNotSpawn()
    {
        var (events, driver, spawns) = Create();

        events.PublishResolved(new HealEvent(2, 2, "heal.addhealth"));

        Assert.Empty(spawns);
        driver.Dispose();
    }

    [Fact]
    public void Dispose_Unsubscribes()
    {
        var (events, driver, spawns) = Create();
        driver.Dispose();

        events.PublishResolved(new HealEvent(2, 2, "heal.bind"));

        Assert.Empty(spawns);
    }
}
