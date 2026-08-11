using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class WitchGraspDriverTests
{
    private static AttackEvent Attack(AttackKind kind = AttackKind.Normal, bool additional = false) =>
        new(1, 2, 3, kind, "test", 10, IsAdditionalDamage: additional);

    private static (GameEventHub Events, StatusIconLedger Ledger, WitchGraspDriver Driver, FakeClock Clock, List<double> Hits, PassiveGate Gate) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(WitchGraspDriver.IconKey, WitchGraspDriver.IconOwner, 4));
        var clock = new FakeClock();
        var hits = new List<double>();
        var gate = new PassiveGate("witch", PassiveCrestIds.Witch);
        gate.Update("witch", true);
        var driver = new WitchGraspDriver(log, events, ledger, clock, damage => hits.Add(damage), gate);
        PassiveEffects.SetPassivesActive(true);
        driver.Start();
        return (events, ledger, driver, clock, hits, gate);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == WitchGraspDriver.IconKey).Current;

    [Fact]
    public void NormalAttack_AddsOneLayer()
    {
        var (events, ledger, driver, _, _, _) = Create();
        events.Publish(Attack());

        Assert.Equal(1, driver.Layers);
        Assert.Equal(1, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void NonNormalOrAdditionalAttacks_DoNotStack()
    {
        var (events, _, driver, _, _, _) = Create();
        events.Publish(Attack(AttackKind.Skill));
        events.Publish(Attack(AttackKind.Charge));
        events.Publish(Attack(AttackKind.Dash));
        events.Publish(Attack(additional: true));

        Assert.Equal(0, driver.Layers);
        driver.Dispose();
    }

    [Fact]
    public void Decay_RemovesOneLayerEveryThreeSeconds()
    {
        var (events, _, driver, clock, _, _) = Create();
        events.Publish(Attack());
        events.Publish(Attack());
        events.Publish(Attack());
        Assert.Equal(3, driver.Layers);

        clock.Advance(3.1);
        driver.Tick(0);
        Assert.Equal(2, driver.Layers);

        clock.Advance(3.1);
        driver.Tick(0);
        Assert.Equal(1, driver.Layers);
        driver.Dispose();
    }

    [Fact]
    public void NormalAttack_RefreshesDecayCooldown()
    {
        var (events, _, driver, clock, _, _) = Create();
        events.Publish(Attack());

        clock.Advance(2.9);
        events.Publish(Attack());
        Assert.Equal(2, driver.Layers);

        clock.Advance(3.1);
        driver.Tick(0);
        Assert.Equal(1, driver.Layers);
        driver.Dispose();
    }

    [Fact]
    public void ReachingFour_DoesNotConsume()
    {
        var (events, ledger, driver, _, hits, _) = Create();
        for (var i = 0; i < 4; i++) events.Publish(Attack());

        Assert.Equal(4, driver.Layers);
        Assert.True(driver.IsCharged);
        Assert.Equal(4, Current(ledger));
        Assert.Empty(hits);
        driver.Dispose();
    }

    [Fact]
    public void NextNormalAttack_ConsumesAndClears()
    {
        var (events, ledger, driver, _, hits, _) = Create();
        for (var i = 0; i < 4; i++) events.Publish(Attack());

        events.Publish(Attack());

        var hit = Assert.Single(hits);
        Assert.Equal(10.0, hit);
        Assert.Equal(0, driver.Layers);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void GateClosed_ResetsLayers()
    {
        var (events, _, driver, _, _, gate) = Create();
        for (var i = 0; i < 3; i++) events.Publish(Attack());

        gate.Update("hunter", true);

        Assert.Equal(0, driver.Layers);
        driver.Dispose();
    }

    [Fact]
    public void Death_ResetsLayers()
    {
        var (events, _, driver, _, _, _) = Create();
        for (var i = 0; i < 3; i++) events.Publish(Attack());

        events.PublishPlayerDied();

        Assert.Equal(0, driver.Layers);
        driver.Dispose();
    }

    [Fact]
    public void HealBenchAndScene_DoNotReset()
    {
        var (events, _, driver, _, _, _) = Create();
        for (var i = 0; i < 3; i++) events.Publish(Attack());

        events.PublishResolved(new HealEvent(1, 1, "test.heal"));
        events.PublishBenchRested();
        events.PublishSceneChanged("test_scene");

        Assert.Equal(3, driver.Layers);
        driver.Dispose();
    }
}
