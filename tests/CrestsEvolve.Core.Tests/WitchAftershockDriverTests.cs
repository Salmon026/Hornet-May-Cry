using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class WitchAftershockDriverTests
{
    private static (GameEventHub Events, StatusIconLedger Ledger, WitchAftershockDriver Driver) Create(
        string crestId = "Witch")
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(WitchAftershockDriver.IconKey, WitchAftershockDriver.IconOwner, 10));
        var gate = new PassiveGate("witch", PassiveCrestIds.Witch);
        var driver = new WitchAftershockDriver(
            log, events, ledger,
            tag => string.Equals(tag, "heal.bind", System.StringComparison.OrdinalIgnoreCase)
                ? HealSourceKind.Bind
                : HealSourceKind.Unknown,
            gate);
        PassiveEffects.SetPassivesActive(true);
        if (string.Equals(crestId, "Witch", System.StringComparison.OrdinalIgnoreCase))
        {
            gate.Update("witch", true);
        }
        driver.Start(crestId);
        return (events, ledger, driver);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == WitchAftershockDriver.IconKey).Current;

    private static bool Visible(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == WitchAftershockDriver.IconKey).Visible;

    [Fact]
    public void BindHeal_AddsOneLayerPerHp()
    {
        var (events, ledger, driver) = Create();
        events.PublishResolved(new HealEvent(2, 2, "heal.bind"));

        Assert.Equal(2, Current(ledger));
        Assert.True(Visible(ledger));
        driver.Dispose();
    }

    [Fact]
    public void NonBindHeal_DoesNotAdd()
    {
        var (events, ledger, driver) = Create();
        events.PublishResolved(new HealEvent(2, 2, "heal.addhealth"));

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void PlayerDamage_ConsumesTwoLayers()
    {
        var (events, ledger, driver) = Create();
        events.PublishResolved(new HealEvent(5, 5, "heal.bind"));
        Assert.Equal(5, Current(ledger));

        events.PublishAfter(new PlayerDamageEvent(2, "hazard.enemy"));

        Assert.Equal(3, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Layers_ClampAtTen()
    {
        var (events, ledger, driver) = Create();
        events.PublishResolved(new HealEvent(12, 12, "heal.bind"));

        Assert.Equal(10, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void ZeroLayers_HidesIcon()
    {
        var (_, ledger, driver) = Create();
        Assert.Equal(0, Current(ledger));
        Assert.False(Visible(ledger));
        driver.Dispose();
    }

    [Fact]
    public void NotWitchCrest_DoesNotAdd()
    {
        var (events, ledger, driver) = Create(crestId: "Hunter");
        events.PublishResolved(new HealEvent(2, 2, "heal.bind"));

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void LifecycleAndCrestSwitch_Reset()
    {
        var (events, ledger, driver) = Create();
        events.PublishResolved(new HealEvent(5, 5, "heal.bind"));
        Assert.Equal(5, Current(ledger));

        events.PublishBenchRested();
        Assert.Equal(0, Current(ledger));

        events.PublishResolved(new HealEvent(5, 5, "heal.bind"));
        events.PublishPlayerDied();
        Assert.Equal(0, Current(ledger));

        events.PublishResolved(new HealEvent(5, 5, "heal.bind"));
        events.PublishSceneChanged("test_scene");
        Assert.Equal(0, Current(ledger));

        events.PublishResolved(new HealEvent(5, 5, "heal.bind"));
        driver.Gate.Update("hunter", true);
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }
}
