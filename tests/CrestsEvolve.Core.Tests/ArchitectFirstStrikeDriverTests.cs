using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ArchitectFirstStrikeDriverTests
{
    private static AttackEvent Attack(double damage = 10, bool additional = false) =>
        new(1, 2, 3, AttackKind.Normal, "test", damage, IsAdditionalDamage: additional);

    private static (GameEventHub Events, StatusIconLedger Ledger, ArchitectFirstStrikeDriver Driver, List<int> Shards) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(ArchitectFirstStrikeDriver.IconKey, ArchitectFirstStrikeDriver.IconOwner, 10));
        var clock = new FakeClock();
        var shards = new List<int>();
        var gate = new PassiveGate("architect", PassiveCrestIds.Architect);
        var driver = new ArchitectFirstStrikeDriver(log, events, ledger, clock, shards.Add, gate);
        PassiveEffects.SetPassivesActive(true);
        gate.Update("toolmaster", true);
        driver.Start();
        return (events, ledger, driver, shards);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == ArchitectFirstStrikeDriver.IconKey).Current;

    [Fact]
    public void NotFull_AttackDoesNotGrantShards()
    {
        var (events, ledger, driver, shards) = Create();
        events.Publish(Attack());

        Assert.Empty(shards);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Full_AttackGrantsDamageAsShardsAndClears()
    {
        var (events, ledger, driver, shards) = Create();
        driver.Tick(10.1f);
        Assert.Equal(10, Current(ledger));

        events.Publish(Attack(damage: 10));

        var granted = Assert.Single(shards);
        Assert.Equal(10, granted);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Full_AdditionalDamageIgnored()
    {
        var (events, ledger, driver, shards) = Create();
        driver.Tick(10.1f);

        events.Publish(Attack(additional: true));

        Assert.Empty(shards);
        Assert.Equal(10, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void BenchAndSceneDoNotReset_DeathResets()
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
        driver.Dispose();
    }
}
