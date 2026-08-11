using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class BeastPredatorDriverTests
{
    private static AttackEvent Charge(double damage = 10, bool additional = false) =>
        new(1, 2, 3, AttackKind.Charge, "test", damage, IsAdditionalDamage: additional);

    private static AttackEvent Normal() =>
        new(1, 2, 3, AttackKind.Normal, "test", 10);

    private static (GameEventHub Events, StatusIconLedger Ledger, BeastPredatorDriver Driver, List<double> Hits) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(BeastPredatorDriver.IconKey, BeastPredatorDriver.IconOwner, 10));
        var clock = new FakeClock();
        var hits = new List<double>();
        var gate = new PassiveGate("beast", PassiveCrestIds.Beast);
        var driver = new BeastPredatorDriver(log, events, ledger, clock, damage => hits.Add(damage), gate);
        PassiveEffects.SetPassivesActive(true);
        gate.Update("warrior", true);
        driver.Start();
        return (events, ledger, driver, hits);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == BeastPredatorDriver.IconKey).Current;

    [Fact]
    public void NotFull_ChargeDoesNotTrigger()
    {
        var (events, ledger, driver, hits) = Create();
        events.Publish(Charge());

        Assert.Empty(hits);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Full_ChargeTriggersAndClears()
    {
        var (events, ledger, driver, hits) = Create();
        driver.Tick(10.1f);
        Assert.Equal(10, Current(ledger));

        events.Publish(Charge(damage: 10));

        var hit = Assert.Single(hits);
        Assert.Equal(10.0, hit);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Full_NormalAttackDoesNotTrigger()
    {
        var (events, ledger, driver, hits) = Create();
        driver.Tick(10.1f);

        events.Publish(Normal());

        Assert.Empty(hits);
        Assert.Equal(10, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Full_AdditionalChargeIgnored()
    {
        var (events, ledger, driver, hits) = Create();
        driver.Tick(10.1f);

        events.Publish(Charge(additional: true));

        Assert.Empty(hits);
        Assert.Equal(10, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void BenchAndSceneDoNotReset_DeathAndCrestSwitchReset()
    {
        var (events, ledger, driver, _) = Create();
        driver.Tick(10.1f);
        Assert.Equal(10, Current(ledger));

        events.PublishBenchRested();
        Assert.Equal(10, Current(ledger));

        events.PublishSceneChanged("test_scene");
        Assert.Equal(10, Current(ledger));

        events.PublishPlayerDied();
        Assert.Equal(0, Current(ledger));

        driver.Tick(10.1f);
        driver.Gate.Update("hunter", true);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }
}
