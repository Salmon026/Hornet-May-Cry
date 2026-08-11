using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ReaperSubBladeDriverTests
{
    private static ReaperSubBladeOptions Options(bool enabled = true) =>
        new(enabled, 10.0, 0.30, 3);

    private static AttackEvent Attack(AttackKind kind = AttackKind.Normal, bool additional = false) =>
        new(1, 2, 3, kind, "test", 10, IsAdditionalDamage: additional);

    private static (
        GameEventHub Events,
        StatusIconLedger Ledger,
        ReaperSubBladeDriver Driver,
        FakeClock Clock,
        PassiveGate Gate) Create(bool enabled = true, string crestId = "reaper")
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(ReaperSubBladeDriver.IconKey, ReaperSubBladeDriver.IconOwner, 3));
        var clock = new FakeClock();
        var gate = new PassiveGate("reaper", PassiveCrestIds.Reaper);
        var driver = new ReaperSubBladeDriver(log, events, ledger, clock, Options(enabled), gate);
        PassiveEffects.SetPassivesActive(true);
        if (string.Equals(crestId, "reaper", System.StringComparison.OrdinalIgnoreCase))
        {
            gate.Update("reaper", true);
        }
        driver.Start(crestId);
        return (events, ledger, driver, clock, gate);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == ReaperSubBladeDriver.IconKey).Current;

    [Fact]
    public void BeforeTenSeconds_NoCharges()
    {
        var (_, ledger, driver, clock, _) = Create();
        clock.Advance(5.0);
        driver.Tick(0);

        Assert.Equal(0, driver.ChargedAttacksRemaining);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Full_GrantsThreeCharges()
    {
        var (_, ledger, driver, clock, _) = Create();
        clock.Advance(10.1);
        driver.Tick(0);

        Assert.Equal(3, driver.ChargedAttacksRemaining);
        Assert.Equal(3, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void NormalAttack_ConsumesOneCharge()
    {
        var (events, ledger, driver, clock, _) = Create();
        clock.Advance(10.1);
        driver.Tick(0);

        events.Publish(Attack());

        Assert.Equal(2, driver.ChargedAttacksRemaining);
        Assert.Equal(2, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void ThreeNormalAttacks_ClearAndRestart()
    {
        var (events, ledger, driver, clock, _) = Create();
        clock.Advance(10.1);
        driver.Tick(0);
        events.Publish(Attack());
        events.Publish(Attack());
        events.Publish(Attack());

        Assert.Equal(0, driver.ChargedAttacksRemaining);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void NonNormalOrAdditionalAttacks_DoNotConsume()
    {
        var (events, _, driver, clock, _) = Create();
        clock.Advance(10.1);
        driver.Tick(0);

        events.Publish(Attack(AttackKind.Skill));
        events.Publish(Attack(AttackKind.Charge));
        events.Publish(Attack(AttackKind.Dash));
        events.Publish(Attack(additional: true));

        Assert.Equal(3, driver.ChargedAttacksRemaining);
        driver.Dispose();
    }

    [Fact]
    public void GateClosed_ResetsCharges()
    {
        var (_, ledger, driver, clock, gate) = Create();
        clock.Advance(10.1);
        driver.Tick(0);

        gate.Update("hunter", true);

        Assert.Equal(0, driver.ChargedAttacksRemaining);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Death_ResetsCharges()
    {
        var (events, ledger, driver, clock, _) = Create();
        clock.Advance(10.1);
        driver.Tick(0);

        events.PublishPlayerDied();

        Assert.Equal(0, driver.ChargedAttacksRemaining);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void BenchAndScene_KeepTimer()
    {
        var (events, _, driver, clock, _) = Create();
        clock.Advance(10.1);
        driver.Tick(0);
        Assert.Equal(3, driver.ChargedAttacksRemaining);

        events.PublishBenchRested();
        Assert.Equal(3, driver.ChargedAttacksRemaining);

        events.PublishSceneChanged("test_scene");
        Assert.Equal(3, driver.ChargedAttacksRemaining);
        driver.Dispose();
    }

    [Fact]
    public void NotReaper_NoCharges()
    {
        var (_, ledger, driver, clock, _) = Create(crestId: "hunter");
        clock.Advance(10.1);
        driver.Tick(0);

        Assert.Equal(0, driver.ChargedAttacksRemaining);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Disabled_DoesNothing()
    {
        var (_, ledger, driver, clock, _) = Create(enabled: false);
        clock.Advance(10.1);
        driver.Tick(0);

        Assert.Equal(0, driver.ChargedAttacksRemaining);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }
}
