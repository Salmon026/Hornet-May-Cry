using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class BeastEnhancementDriverTests
{
    private static (GameEventHub Events, StatusIconLedger Ledger, BeastEnhancementDriver Driver, List<float> Adds) Create(
        Func<float> remainingSource)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(BeastEnhancementDriver.IconKey, BeastEnhancementDriver.IconOwner, 10));
        var adds = new List<float>();
        var gate = new PassiveGate("beast", PassiveCrestIds.Beast);
        var driver = new BeastEnhancementDriver(
            log, events, ledger, remainingSource, seconds => adds.Add(seconds), gate);
        PassiveEffects.SetPassivesActive(true);
        gate.Update("warrior", true);
        driver.Start();
        return (events, ledger, driver, adds);
    }

    private static (GameEventHub Events, StatusIconLedger Ledger, BeastEnhancementDriver Driver, List<float> Adds) Create(
        float remaining) =>
        Create(() => remaining);

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == BeastEnhancementDriver.IconKey).Current;

    private static bool Visible(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == BeastEnhancementDriver.IconKey).Visible;

    private static int Max(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == BeastEnhancementDriver.IconKey).Max;

    [Fact]
    public void Tick_ShowsTicksAndVisibleOnlyWhenActive()
    {
        var (_, ledger, driver, _) = Create(remaining: 7.4f);
        driver.Tick();
        Assert.Equal(8, Current(ledger));
        Assert.Equal(8, Max(ledger));
        Assert.True(Visible(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Tick_DynamicMaxGrowsWithRemainingAndKeepsMaxAfterDecay()
    {
        var remaining = 5f;
        var (_, ledger, driver, _) = Create(() => remaining);
        driver.Tick();
        Assert.Equal(5, Current(ledger));
        Assert.Equal(5, Max(ledger));

        remaining = 9f;
        driver.Tick();
        Assert.Equal(9, Current(ledger));
        Assert.Equal(9, Max(ledger));

        remaining = 7.2f;
        driver.Tick();
        Assert.Equal(8, Current(ledger));
        Assert.Equal(9, Max(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Tick_ZeroRemaining_HidesIcon()
    {
        var (_, ledger, driver, _) = Create(remaining: 0f);
        driver.Tick();
        Assert.Equal(0, Current(ledger));
        Assert.False(Visible(ledger));
        driver.Dispose();
    }

    [Fact]
    public void KillWhileActive_AddsFourSeconds()
    {
        var (events, _, driver, adds) = Create(remaining: 3f);
        events.Publish(new EnemyKilledEvent(1, "test"));

        var add = Assert.Single(adds);
        Assert.Equal(4f, add);
        driver.Dispose();
    }

    [Fact]
    public void KillWhileInactive_DoesNotAdd()
    {
        var (events, _, driver, adds) = Create(remaining: 0f);
        events.Publish(new EnemyKilledEvent(1, "test"));

        Assert.Empty(adds);
        driver.Dispose();
    }
}
