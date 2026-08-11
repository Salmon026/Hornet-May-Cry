using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class WitchSwiftDriverTests
{
    private static AttackEvent Attack(bool additional = false) =>
        new(1, 2, 3, AttackKind.Normal, "test", 10, IsAdditionalDamage: additional);

    private static (GameEventHub Events, StatusIconLedger Ledger, WitchSwiftDriver Driver, List<int> Invulns, List<int> Triggers, PassiveGate Gate) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(WitchSwiftDriver.IconKey, WitchSwiftDriver.IconOwner, 10));
        var invulns = new List<int>();
        var triggers = new List<int>();
        var gate = new PassiveGate("witch", PassiveCrestIds.Witch);
        gate.Update("witch", true);
        var driver = new WitchSwiftDriver(
            log, events, ledger, gate, () => false,
            () => invulns.Add(1), () => triggers.Add(1));
        PassiveEffects.SetPassivesActive(true);
        driver.Start("witch");
        return (events, ledger, driver, invulns, triggers, gate);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == WitchSwiftDriver.IconKey).Current;

    [Fact]
    public void Dash_AddsOneLayer()
    {
        var (events, ledger, driver, _, _, _) = Create();
        events.PublishDashStarted();

        Assert.Equal(1, driver.Layers);
        Assert.Equal(1, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void OddLayers_DashDoesNotGrantInvulnerability()
    {
        var (events, _, driver, invulns, _, _) = Create();
        events.PublishDashStarted();

        Assert.Empty(invulns);
        driver.Dispose();
    }

    [Fact]
    public void EvenLayers_DashGrantsInvulnerability()
    {
        var (events, _, driver, invulns, _, _) = Create();
        events.PublishDashStarted();
        events.PublishDashStarted();

        Assert.Equal(2, driver.Layers);
        Assert.Single(invulns);

        events.PublishDashStarted();
        Assert.Equal(3, driver.Layers);
        Assert.Single(invulns);
        driver.Dispose();
    }

    [Fact]
    public void HoldSprint_AccumulatesEveryPointEightSeconds()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(WitchSwiftDriver.IconKey, WitchSwiftDriver.IconOwner, 10));
        var gate = new PassiveGate("witch", PassiveCrestIds.Witch);
        gate.Update("witch", true);
        var sprintActive = true;
        var driver = new WitchSwiftDriver(
            log, events, ledger, gate, () => sprintActive, () => { }, () => { });
        PassiveEffects.SetPassivesActive(true);
        driver.Start("witch");

        driver.Tick(0.8f);
        Assert.Equal(1, driver.Layers);
        driver.Tick(0.8f);
        Assert.Equal(2, driver.Layers);
        driver.Tick(0.7f);
        Assert.Equal(2, driver.Layers);
        driver.Tick(0.1f);
        Assert.Equal(3, driver.Layers);

        sprintActive = false;
        driver.Tick(5.0f);
        Assert.Equal(3, driver.Layers);
        driver.Dispose();
    }

    [Fact]
    public void FullTen_NextAttack_TriggersAndClears()
    {
        var (events, ledger, driver, invulns, triggers, _) = Create();
        for (var i = 0; i < 10; i++) events.PublishDashStarted();
        Assert.Equal(10, driver.Layers);
        Assert.Equal(5, invulns.Count); // 2/4/6/8/10 共 5 次偶数层

        events.Publish(Attack());

        Assert.Single(triggers);
        Assert.Equal(0, driver.Layers);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void AdditionalAttack_DoesNotTrigger()
    {
        var (events, _, driver, _, triggers, _) = Create();
        for (var i = 0; i < 10; i++) events.PublishDashStarted();

        events.Publish(Attack(additional: true));

        Assert.Empty(triggers);
        Assert.Equal(10, driver.Layers);
        driver.Dispose();
    }

    [Fact]
    public void GateClosed_ResetsLayers()
    {
        var (events, _, driver, _, _, gate) = Create();
        for (var i = 0; i < 5; i++) events.PublishDashStarted();

        gate.Update("hunter", true);

        Assert.Equal(0, driver.Layers);
        driver.Dispose();
    }

    [Fact]
    public void Death_ResetsLayers()
    {
        var (events, _, driver, _, _, _) = Create();
        for (var i = 0; i < 5; i++) events.PublishDashStarted();

        events.PublishPlayerDied();

        Assert.Equal(0, driver.Layers);
        driver.Dispose();
    }

    [Fact]
    public void HealBenchAndScene_DoNotReset()
    {
        var (events, _, driver, _, _, _) = Create();
        for (var i = 0; i < 5; i++) events.PublishDashStarted();

        events.PublishResolved(new HealEvent(1, 1, "test.heal"));
        events.PublishBenchRested();
        events.PublishSceneChanged("test_scene");

        Assert.Equal(5, driver.Layers);
        driver.Dispose();
    }
}
