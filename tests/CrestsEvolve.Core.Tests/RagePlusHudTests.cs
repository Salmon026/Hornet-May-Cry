using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Rage;
using CrestsEvolve.Features.StatusIcons;
using System.Linq;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class RagePlusHudTests
{
    private static (GameEventHub Events, DriverTestGameApi Game, RageFeature Rage) Create(
        string crestId,
        int health,
        int maxHealth)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var game = new DriverTestGameApi { CurrentCrestId = crestId, CurrentHealth = health, MaxHealth = maxHealth };
        var behaviors = new RageBehaviorRegistry();
        behaviors.Register(new DefaultRageBehavior(RageBalanceOptions.Defaults));
        behaviors.Register(new HunterRageBehavior(HunterBalanceOptions.Defaults));
        behaviors.Register(new WandererRageBehavior());
        behaviors.Register(new ReaperRageBehavior());
        var rage = new RageFeature(
            log,
            events,
            game,
            behaviors,
            RageBalanceOptions.Defaults,
            hasFracturedMask: () => false,
            hasBlueHealth: () => false,
            currentStacks: () => 0,
            isEnhancing: () => false);
        rage.Start();
        return (events, game, rage);
    }

    private static StatusIconLedger RegisterLedger()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(RagePlusHudDriver.HunterIconKey, RagePlusHudDriver.IconOwner, 10));
        ledger.Register(new StatusIconDefinition(RagePlusHudDriver.WandererIconKey, RagePlusHudDriver.IconOwner, 10));
        return ledger;
    }

    private static void PublishSixHits(GameEventHub events)
    {
        for (var i = 0; i < 6; i++)
        {
            events.PublishEnemyDamageResolved(new AttackEvent(i + 1, 1, 2, AttackKind.Normal, "test", 10));
        }
    }

    [Fact]
    public void Ticks_And_Format_Helpers()
    {
        Assert.Equal(10, RagePlusHudDriver.Ticks(9.2));
        Assert.Equal(0, RagePlusHudDriver.Ticks(0));
        Assert.Equal(0, RagePlusHudDriver.Ticks(-1));
        Assert.Equal("2%", RagePlusHudDriver.FormatPercent(0.02));
        Assert.Equal("100%", RagePlusHudDriver.FormatPercent(1.5));
    }

    [Fact]
    public void Hunter_SuperRage_ShowsDamageAndRemaining()
    {
        var (events, _, rage) = Create("hunter", 1, 1);
        var ledger = RegisterLedger();
        var driver = new RagePlusHudDriver(rage, ledger, () => 20, () => 0.0, 5, 0.02);
        driver.Start();
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));
        PublishSixHits(events);

        var icon = ledger.Snapshot().Icons.Single(i => i.Key == RagePlusHudDriver.HunterIconKey);
        Assert.True(icon.Visible);
        Assert.Equal(10, icon.Current);
        Assert.Equal("25", icon.Text); // 20 平A + 1 层 × 5
    }

    [Fact]
    public void Wanderer_SuperRage_ShowsCritChanceAndRemaining()
    {
        var (events, _, rage) = Create("wanderer", 1, 1);
        var ledger = RegisterLedger();
        var driver = new RagePlusHudDriver(rage, ledger, () => 20, () => 0.02, 5, 0.02);
        driver.Start();
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));
        PublishSixHits(events);

        var icon = ledger.Snapshot().Icons.Single(i => i.Key == RagePlusHudDriver.WandererIconKey);
        Assert.True(icon.Visible);
        Assert.Equal(10, icon.Current);
        Assert.Equal("4%", icon.Text); // 原版 2% + 1 层 × 2%
    }

    [Fact]
    public void NormalRage_HidesBothIcons()
    {
        var (events, _, rage) = Create("hunter", 1, 5);
        var ledger = RegisterLedger();
        var driver = new RagePlusHudDriver(rage, ledger, () => 20, () => 0.02, 5, 0.02);
        driver.Start();
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        var snap = ledger.Snapshot();
        Assert.False(snap.Icons.Single(i => i.Key == RagePlusHudDriver.HunterIconKey).Visible);
        Assert.False(snap.Icons.Single(i => i.Key == RagePlusHudDriver.WandererIconKey).Visible);
    }

    [Fact]
    public void Dispose_HidesIcons()
    {
        var (events, _, rage) = Create("hunter", 1, 1);
        var ledger = RegisterLedger();
        var driver = new RagePlusHudDriver(rage, ledger, () => 20, () => 0.02, 5, 0.02);
        driver.Start();
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        driver.Dispose();

        var snap = ledger.Snapshot();
        Assert.False(snap.Icons.Single(i => i.Key == RagePlusHudDriver.HunterIconKey).Visible);
        Assert.False(snap.Icons.Single(i => i.Key == RagePlusHudDriver.WandererIconKey).Visible);
    }
}
