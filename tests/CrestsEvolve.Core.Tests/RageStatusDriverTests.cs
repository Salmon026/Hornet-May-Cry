using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Rage;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class RageStatusDriverTests
{
    private static (GameEventHub Events, StatusIconLedger Ledger, DriverTestGameApi Game, RageStatusDriver Driver) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(RageStatusDriver.IconKey, RageStatusDriver.IconOwner, 1));
        var game = new DriverTestGameApi { MaxHealth = 5, CurrentHealth = 5 };
        var behaviors = new RageBehaviorRegistry();
        behaviors.Register(new DefaultRageBehavior(RageBalanceOptions.Defaults));
        var rage = new RageFeature(log, events, game, behaviors, RageBalanceOptions.Defaults);
        rage.Start();
        var driver = new RageStatusDriver(rage, ledger);
        return (events, ledger, game, driver);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == RageStatusDriver.IconKey).Current;

    [Fact]
    public void OneMask_EntersRage_IconOne()
    {
        var (events, ledger, game, driver) = Create();
        driver.Start();
        game.CurrentHealth = 1;

        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        Assert.Equal(1, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Healthy_IconZero()
    {
        var (events, ledger, game, driver) = Create();
        driver.Start();
        game.CurrentHealth = 5;

        events.PublishAfter(new PlayerDamageEvent(0, "test"));

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void RecoverToHealthy_IconZero()
    {
        var (events, ledger, game, driver) = Create();
        driver.Start();
        game.CurrentHealth = 1;
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));
        Assert.Equal(1, Current(ledger));

        game.CurrentHealth = 5;
        events.PublishResolved(new HealEvent(4, 4, "test.heal"));

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void LifecycleReset_IconZero()
    {
        var (events, ledger, game, driver) = Create();
        driver.Start();
        game.CurrentHealth = 1;
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        game.CurrentHealth = 5;
        events.PublishBenchRested();

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }
}
