using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ArchitectElectrocuteDriverTests
{
    private static AttackEvent Damage(AttackKind kind = AttackKind.Normal, double damage = 10, bool isHeroDamage = true) =>
        new(1, 2, 3, kind, "test." + kind, damage, IsAdditionalDamage: false, IsHeroDamage: isHeroDamage);

    private static ArchitectElectrocuteOptions Options() =>
        new(true, 15.0, 3, 3.0, 3.0);

    private static (GameEventHub Events, StatusIconLedger Ledger, ArchitectElectrocuteDriver Driver, FakeClock Clock, List<double> Explosions, PassiveGate Gate) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(ArchitectElectrocuteDriver.IconKey, ArchitectElectrocuteDriver.IconOwner, 3));
        var clock = new FakeClock();
        var explosions = new List<double>();
        var gate = new PassiveGate("architect", PassiveCrestIds.Architect);
        gate.Update("toolmaster", true);
        var driver = new ArchitectElectrocuteDriver(
            log, events, ledger, clock, Options(), gate,
            damage => { explosions.Add(damage); return true; });
        PassiveEffects.SetPassivesActive(true);
        driver.Start("toolmaster");
        return (events, ledger, driver, clock, explosions, gate);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == ArchitectElectrocuteDriver.IconKey).Current;

    private static void ReadyBase(FakeClock clock, ArchitectElectrocuteDriver driver)
    {
        clock.Advance(15.1);
        driver.Tick(0);
    }

    [Fact]
    public void BeforeFifteenSeconds_NoBaseLayer()
    {
        var (_, ledger, driver, clock, _, _) = Create();
        clock.Advance(14.9);
        driver.Tick(0);

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void AfterFifteenSeconds_BaseGrantsOneLayer()
    {
        var (_, ledger, driver, clock, _, _) = Create();
        ReadyBase(clock, driver);

        Assert.Equal(1, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Damage_AddsLayer_AnyKind()
    {
        var (events, ledger, driver, _, _, _) = Create();
        events.PublishEnemyDamageResolved(Damage(AttackKind.Normal));
        events.PublishEnemyDamageResolved(Damage(AttackKind.Skill));
        events.PublishEnemyDamageResolved(Damage(AttackKind.Charge));

        Assert.Equal(3, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void NonHeroOrAdditionalDamage_Ignored()
    {
        var (events, ledger, driver, _, _, _) = Create();
        events.PublishEnemyDamageResolved(Damage(isHeroDamage: false));
        events.PublishEnemyDamageResolved(Damage() with { IsAdditionalDamage = true });

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void ReachingFull_DoesNotTriggerSameHit()
    {
        var (events, ledger, driver, _, explosions, _) = Create();
        events.PublishEnemyDamageResolved(Damage());
        events.PublishEnemyDamageResolved(Damage());
        Assert.Equal(2, Current(ledger));

        events.PublishEnemyDamageResolved(Damage());

        Assert.Equal(3, Current(ledger));
        Assert.Empty(explosions);
        driver.Dispose();
    }

    [Fact]
    public void Full_NextDamage_TriggersExplosionAndClears()
    {
        var (events, ledger, driver, _, explosions, _) = Create();
        events.PublishEnemyDamageResolved(Damage());
        events.PublishEnemyDamageResolved(Damage());
        events.PublishEnemyDamageResolved(Damage());
        Assert.Equal(3, Current(ledger));

        events.PublishEnemyDamageResolved(Damage(damage: 10));

        var explosion = Assert.Single(explosions);
        Assert.Equal(30.0, explosion);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void ExplosionFailure_StillClears()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(ArchitectElectrocuteDriver.IconKey, ArchitectElectrocuteDriver.IconOwner, 3));
        var clock = new FakeClock();
        var gate = new PassiveGate("architect", PassiveCrestIds.Architect);
        gate.Update("toolmaster", true);
        var driver = new ArchitectElectrocuteDriver(
            log, events, ledger, clock, Options(), gate, _ => false);
        PassiveEffects.SetPassivesActive(true);
        driver.Start("toolmaster");

        events.PublishEnemyDamageResolved(Damage());
        events.PublishEnemyDamageResolved(Damage());
        events.PublishEnemyDamageResolved(Damage());
        events.PublishEnemyDamageResolved(Damage());

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void GateClosed_Resets()
    {
        var (events, ledger, driver, _, _, gate) = Create();
        events.PublishEnemyDamageResolved(Damage());

        gate.Update("hunter", true);

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void BenchAndScene_DoNotReset_DeathResets()
    {
        var (events, ledger, driver, clock, _, _) = Create();
        ReadyBase(clock, driver);
        Assert.Equal(1, Current(ledger));

        events.PublishBenchRested();
        Assert.Equal(1, Current(ledger));

        events.PublishSceneChanged("test_scene");
        Assert.Equal(1, Current(ledger));

        events.PublishPlayerDied();
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }
}
