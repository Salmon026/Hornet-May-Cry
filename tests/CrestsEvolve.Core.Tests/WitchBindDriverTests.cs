using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class WitchBindDriverTests
{
    private static (GameEventHub Events, FakeClock Clock, WitchBindDriver Driver, List<int> Silk) Create(
        string crestId = "Witch")
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var clock = new FakeClock();
        var silk = new List<int>();
        var gate = new PassiveGate("witch", PassiveCrestIds.Witch);
        var driver = new WitchBindDriver(
            log, events, clock,
            tag => string.Equals(tag, "heal.bind", System.StringComparison.OrdinalIgnoreCase)
                ? HealSourceKind.Bind
                : HealSourceKind.Unknown,
            silk.Add,
            gate);
        PassiveEffects.SetPassivesActive(true);
        if (string.Equals(crestId, "Witch", System.StringComparison.OrdinalIgnoreCase))
        {
            gate.Update("witch", true);
        }
        driver.Start(crestId);
        return (events, clock, driver, silk);
    }

    [Fact]
    public void BindHeal_ActivatesChainAndExpires()
    {
        var (events, clock, driver, _) = Create();
        events.PublishResolved(new HealEvent(1, 1, "heal.bind"));

        Assert.True(driver.IsChainActive);
        clock.Advance(3.1);
        driver.Tick();
        Assert.False(driver.IsChainActive);
        driver.Dispose();
    }

    [Fact]
    public void BindWithoutHeal_RefundsAfterDelay()
    {
        var (events, clock, driver, silk) = Create();
        events.PublishBindCompleted();

        clock.Advance(0.9);
        driver.Tick();

        var refund = Assert.Single(silk);
        Assert.Equal(5, refund);
        driver.Dispose();
    }

    [Fact]
    public void BindWithHeal_CancelsRefund()
    {
        var (events, clock, driver, silk) = Create();
        events.PublishBindCompleted();
        clock.Advance(0.5);
        events.PublishResolved(new HealEvent(1, 1, "heal.bind"));

        clock.Advance(1.0);
        driver.Tick();

        Assert.Empty(silk);
        driver.Dispose();
    }

    [Fact]
    public void NotWitch_NoRefund()
    {
        var (events, clock, driver, silk) = Create(crestId: "Hunter");
        events.PublishBindCompleted();

        clock.Advance(1.0);
        driver.Tick();

        Assert.Empty(silk);
        driver.Dispose();
    }

    [Fact]
    public void BenchDeathScene_ResetChain()
    {
        var (events, clock, driver, _) = Create();
        events.PublishResolved(new HealEvent(1, 1, "heal.bind"));
        Assert.True(driver.IsChainActive);

        events.PublishBenchRested();
        Assert.False(driver.IsChainActive);

        events.PublishResolved(new HealEvent(1, 1, "heal.bind"));
        events.PublishPlayerDied();
        Assert.False(driver.IsChainActive);

        events.PublishResolved(new HealEvent(1, 1, "heal.bind"));
        events.PublishSceneChanged("test_scene");
        Assert.False(driver.IsChainActive);
        driver.Dispose();
    }
}
