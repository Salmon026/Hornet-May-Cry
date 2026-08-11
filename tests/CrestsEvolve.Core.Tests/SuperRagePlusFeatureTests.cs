using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.Features.Rage;
using CrestsEvolve.GameInterop.Patches;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class SuperRagePlusFeatureTests
{
    private static (GameEventHub Events, DriverTestGameApi Game, RageFeature Rage) Create(
        string crestId,
        int health,
        int maxHealth,
        bool fractured = false,
        bool blue = false)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var game = new DriverTestGameApi { CurrentCrestId = crestId, CurrentHealth = health, MaxHealth = maxHealth };
        var behaviors = new RageBehaviorRegistry();
        behaviors.Register(new DefaultRageBehavior(RageBalanceOptions.Defaults));
        behaviors.Register(new BeastRageBehavior());
        behaviors.Register(new WitchRageBehavior());
        var rage = new RageFeature(
            log,
            events,
            game,
            behaviors,
            RageBalanceOptions.Defaults,
            hasFracturedMask: () => fractured,
            hasBlueHealth: () => blue,
            currentStacks: () => 0,
            isEnhancing: () => false);
        rage.Start();
        return (events, game, rage);
    }

    [Fact]
    public void Beast_ManualRequest_EntersWithoutFracturedMask()
    {
        var (events, _, rage) = Create("warrior", 1, 5, fractured: false);
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));
        Assert.Equal(RageMode.Rage, rage.CurrentMode);

        rage.SetManualSuperRageRequested(true);
        rage.Tick(0);

        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);
    }

    [Fact]
    public void Beast_ManualRequest_EntersWithFracturedMask()
    {
        var (events, _, rage) = Create("warrior", 1, 5, fractured: true);
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));
        Assert.Equal(RageMode.Rage, rage.CurrentMode);

        rage.SetManualSuperRageRequested(true);
        rage.Tick(0);

        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);
    }

    [Fact]
    public void Witch_SuperRage_AllowsHeals()
    {
        var (events, _, rage) = Create("witch", 1, 1);
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));
        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);

        Assert.False(events.InterceptHeal(new HealEvent(1, 0, "heal.addhealth")));
    }

    [Fact]
    public void Witch_AutoSuperRage_RejectedWithFracturedMask()
    {
        var (events, _, rage) = Create("witch", 1, 1, fractured: true);
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        Assert.Equal(RageMode.Rage, rage.CurrentMode);
    }

    [Fact]
    public void ShamanCostReduction_FloorZero()
    {
        Assert.Equal(0, ShamanSuperRageSilkCostPatch.ApplyCostReduction(0));
        Assert.Equal(0, ShamanSuperRageSilkCostPatch.ApplyCostReduction(1));
        Assert.Equal(2, ShamanSuperRageSilkCostPatch.ApplyCostReduction(3));
        Assert.Equal(8, ShamanSuperRageSilkCostPatch.ApplyCostReduction(9));
    }

}
