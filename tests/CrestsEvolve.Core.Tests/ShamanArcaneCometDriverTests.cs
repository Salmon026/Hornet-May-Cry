using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ShamanArcaneCometDriverTests
{
    private sealed class SpawnCounter
    {
        public int Count;
    }

    private static AttackEvent SkillDamage(bool isHeroDamage = true, bool additional = false) =>
        new(1, 2, 3, AttackKind.Skill, "enemy.damage.Spell", 10, IsAdditionalDamage: additional, IsHeroDamage: isHeroDamage);

    private static AttackEvent NormalDamage() =>
        new(1, 2, 3, AttackKind.Normal, "enemy.damage.Nail", 10, IsHeroDamage: true);

    private static (GameEventHub Events, StatusIconLedger Ledger, ShamanArcaneCometDriver Driver, SpawnCounter Spawns) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(ShamanArcaneCometDriver.IconKey, ShamanArcaneCometDriver.IconOwner, 10));
        var clock = new FakeClock();
        var spawns = new SpawnCounter();
        var gate = new PassiveGate("shaman", PassiveCrestIds.Shaman);
        var driver = new ShamanArcaneCometDriver(log, events, ledger, clock, () => spawns.Count++, gate);
        PassiveEffects.SetPassivesActive(true);
        gate.Update("spell", true);
        driver.Start();
        return (events, ledger, driver, spawns);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == ShamanArcaneCometDriver.IconKey).Current;

    [Fact]
    public void NotFull_SkillDamageDoesNotSpawn()
    {
        var (events, ledger, driver, spawns) = Create();
        events.PublishEnemyDamageResolved(SkillDamage());

        Assert.Equal(0, spawns.Count);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Full_SkillDamageSpawnsAndClears()
    {
        var (events, ledger, driver, spawns) = Create();
        driver.Tick(10.1f);
        Assert.Equal(10, Current(ledger));

        events.PublishEnemyDamageResolved(SkillDamage());

        Assert.Equal(1, spawns.Count);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Full_NonSkillOrNonHeroOrAdditionalIgnored()
    {
        var (events, ledger, driver, spawns) = Create();
        driver.Tick(10.1f);

        events.PublishEnemyDamageResolved(NormalDamage());
        events.PublishEnemyDamageResolved(SkillDamage(isHeroDamage: false));
        events.PublishEnemyDamageResolved(SkillDamage(additional: true));

        Assert.Equal(0, spawns.Count);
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
