using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class CrestCycleDriverTests
{
    private static AttackEvent Attack(AttackKind kind = AttackKind.Normal) =>
        new(1, 2, 3, kind, "test", 10);

    private static (GameEventHub Events, StatusIconLedger Ledger, CrestCycleDriver Driver) Create(
        string crestId,
        string key,
        CycleClearOn clearOn)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(key, crestId, 3));
        var clock = new FakeClock();
        var timer = new StatusIconTimer(
            ledger,
            new StatusIconDefinition(key, crestId, 3),
            StatusIconCountDirection.CountUp,
            holdAtEnd: true,
            clock,
            initialCurrent: 0);
        var driver = new CrestCycleDriver(
            log, events, timer, crestId, clearOn);
        PassiveEffects.SetPassivesActive(true);
        return (events, ledger, driver);
    }

    private static int Current(StatusIconLedger ledger, string key) =>
        ledger.Snapshot().Icons.Single(i => i.Key == key).Current;

    [Fact]
    public void CountsUp_ThenHoldsAtMax()
    {
        var (_, ledger, driver) = Create("witch", "witch.cycle", CycleClearOn.OnAttack);
        driver.Start();

        for (var i = 0; i < 3; i++) driver.Tick(1);
        Assert.Equal(3, Current(ledger, "witch.cycle"));

        driver.Tick(10);
        Assert.Equal(3, Current(ledger, "witch.cycle"));
        driver.Dispose();
    }

    [Fact]
    public void Witch_AttackClears()
    {
        var (events, ledger, driver) = Create("witch", "witch.cycle", CycleClearOn.OnAttack);
        driver.Start();
        for (var i = 0; i < 3; i++) driver.Tick(1);

        events.Publish(Attack());

        Assert.Equal(0, Current(ledger, "witch.cycle"));
        driver.Dispose();
    }

    [Fact]
    public void Shaman_OnlySkillHitClears()
    {
        var (events, ledger, driver) = Create("shaman", "shaman.cycle", CycleClearOn.OnSkillHit);
        driver.Start();
        for (var i = 0; i < 3; i++) driver.Tick(1);

        events.Publish(Attack());
        Assert.Equal(3, Current(ledger, "shaman.cycle"));

        events.Publish(Attack(AttackKind.Skill));
        Assert.Equal(0, Current(ledger, "shaman.cycle"));
        driver.Dispose();
    }

    [Fact]
    public void Architect_AnyDamageClears()
    {
        var (events, ledger, driver) = Create("architect", "architect.cycle", CycleClearOn.OnAnyDamage);
        driver.Start();
        for (var i = 0; i < 3; i++) driver.Tick(1);

        events.Publish(Attack(AttackKind.Dash));

        Assert.Equal(0, Current(ledger, "architect.cycle"));
        driver.Dispose();
    }

    [Fact]
    public void CrestSwitch_DoesNotResetTimer()
    {
        var (events, ledger, driver) = Create("witch", "witch.cycle", CycleClearOn.OnAttack);
        driver.Start();
        driver.Tick(2);

        events.Publish(new CrestChangedEvent("witch", "hunter"));

        driver.Tick(1);
        Assert.Equal(3, Current(ledger, "witch.cycle"));

        events.Publish(Attack());
        Assert.Equal(0, Current(ledger, "witch.cycle"));
        driver.Dispose();
    }

    [Fact]
    public void TimerContinuesAcrossCrestSwitch_UntilCleared()
    {
        PassiveEffects.SetPassivesActive(true);
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("shaman.cycle", "shaman", 3));
        var clock = new FakeClock();
        var timer = new StatusIconTimer(
            ledger,
            new StatusIconDefinition("shaman.cycle", "shaman", 3),
            StatusIconCountDirection.CountUp,
            holdAtEnd: true,
            clock,
            initialCurrent: 0);
        var driver = new CrestCycleDriver(log, events, timer, "shaman", CycleClearOn.OnSkillHit);
        driver.Start();

        driver.Tick(1);
        events.Publish(new CrestChangedEvent("shaman", "hunter"));
        driver.Tick(1);
        driver.Tick(1);
        Assert.Equal(3, Current(ledger, "shaman.cycle"));

        events.Publish(Attack(AttackKind.Skill));
        Assert.Equal(0, Current(ledger, "shaman.cycle"));
        driver.Dispose();
    }
}
