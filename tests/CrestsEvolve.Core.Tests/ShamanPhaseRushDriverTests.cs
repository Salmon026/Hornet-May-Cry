using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ShamanPhaseRushDriverTests
{
    private static (GameEventHub Events, StatusIconLedger Ledger, ShamanPhaseRushDriver Driver, List<int> Brews, PassiveGate Gate) Create(
        string crestId = "spell")
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(ShamanPhaseRushDriver.IconKey, ShamanPhaseRushDriver.IconOwner, 8));
        var brews = new List<int>();
        var gate = new PassiveGate("shaman", PassiveCrestIds.Shaman);
        if (string.Equals(crestId, "spell", System.StringComparison.OrdinalIgnoreCase))
        {
            gate.Update("spell", true);
        }
        var driver = new ShamanPhaseRushDriver(
            log, events, ledger, new FakeClock(), gate, () => brews.Add(1));
        PassiveEffects.SetPassivesActive(true);
        driver.Start(crestId);
        return (events, ledger, driver, brews, gate);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == ShamanPhaseRushDriver.IconKey).Current;

    [Fact]
    public void SpellKilled_FillsToEightAndGrantsBrew()
    {
        var (events, ledger, driver, brews, _) = Create();
        events.PublishSpellKilled();

        Assert.Single(brews);
        Assert.Equal(8, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Countdown_DecaysOnePerSecond()
    {
        var (events, ledger, driver, _, _) = Create();
        events.PublishSpellKilled();

        driver.Tick(1.0f);
        Assert.Equal(7, Current(ledger));
        driver.Tick(3.0f);
        Assert.Equal(4, Current(ledger));
        driver.Tick(4.0f);
        Assert.Equal(0, Current(ledger));
        driver.Tick(10.0f);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void AnotherSpellKill_RefreshesToEight()
    {
        var (events, ledger, driver, brews, _) = Create();
        events.PublishSpellKilled();
        driver.Tick(3.0f);
        Assert.Equal(5, Current(ledger));

        events.PublishSpellKilled();

        Assert.Equal(2, brews.Count);
        Assert.Equal(8, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void NotSpellCrest_DoesNotTrigger()
    {
        var (events, ledger, driver, brews, _) = Create(crestId: "hunter");
        events.PublishSpellKilled();

        Assert.Empty(brews);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void GateClosed_ResetsCountdown()
    {
        var (events, ledger, driver, _, gate) = Create();
        events.PublishSpellKilled();

        gate.Update("hunter", true);

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Death_ResetsCountdown()
    {
        var (events, ledger, driver, _, _) = Create();
        events.PublishSpellKilled();

        events.PublishPlayerDied();

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void BenchAndScene_KeepCountdown()
    {
        var (events, ledger, driver, _, _) = Create();
        events.PublishSpellKilled();
        driver.Tick(2.0f);
        Assert.Equal(6, Current(ledger));

        events.PublishBenchRested();
        events.PublishSceneChanged("test_scene");
        driver.Tick(1.0f);

        Assert.Equal(5, Current(ledger));
        driver.Dispose();
    }

}
