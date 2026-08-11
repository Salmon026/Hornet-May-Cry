using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.Features.Rage;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class RageFeatureTests
{
    private static (GameEventHub Events, DriverTestGameApi Game, RageFeature Rage) Create(
        string crestId = "none",
        int health = 5,
        int maxHealth = 5,
        bool fractured = false,
        bool blue = false,
        Func<bool>? isRageToolEquipped = null)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var game = new DriverTestGameApi { CurrentCrestId = crestId, CurrentHealth = health, MaxHealth = maxHealth };
        var behaviors = new RageBehaviorRegistry();
        behaviors.Register(new DefaultRageBehavior(RageBalanceOptions.Defaults));
        behaviors.Register(new HunterRageBehavior(HunterBalanceOptions.Defaults));
        var rage = new RageFeature(
            log,
            events,
            game,
            behaviors,
            RageBalanceOptions.Defaults,
            hasFracturedMask: () => fractured,
            hasBlueHealth: () => blue,
            currentStacks: () => 0,
            isEnhancing: () => false,
            isRageToolEquipped: isRageToolEquipped);
        rage.Start();
        return (events, game, rage);
    }

    [Fact]
    public void OneMask_DefaultBehavior_EntersRage()
    {
        var (events, game, rage) = Create(crestId: "none", health: 1, maxHealth: 5);
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        Assert.Equal(RageMode.Rage, rage.CurrentMode);
    }

    [Fact]
    public void MaxHealthOne_DefaultBehavior_EntersSuperRage()
    {
        var (events, _, rage) = Create(crestId: "none", health: 1, maxHealth: 1);
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);
    }

    [Fact]
    public void FullHealth_StaysNone()
    {
        var (events, _, rage) = Create(health: 5, maxHealth: 5);
        events.PublishAfter(new PlayerDamageEvent(0, "test"));

        Assert.Equal(RageMode.None, rage.CurrentMode);
    }

    [Fact]
    public void Hunter_SuperRage_AutoRequiresMaxHealthOne()
    {
        var (events, game, rage) = Create(crestId: "hunter", health: 1, maxHealth: 5);
        events.Publish(new CrestChangedEvent("none", "hunter"));
        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        // 一格血但上限不是一格：猎手只进入亡怒，不自动进入超级亡怒。
        Assert.Equal(RageMode.Rage, rage.CurrentMode);

        game.MaxHealth = 1;
        events.PublishAfter(new PlayerDamageEvent(0, "test"));
        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);
    }

    [Fact]
    public void Hunter_HealIntercept_RefreshesSuperRage()
    {
        var (events, game, rage) = Create(crestId: "hunter", health: 1, maxHealth: 1);
        events.Publish(new CrestChangedEvent("none", "hunter"));
        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);

        rage.Tick(5.0);
        Assert.True(rage.Snapshot.RemainingSeconds <= 5.0 + 0.001);

        var consumed = events.InterceptHeal(new HealEvent(1, 0, "heal.test"));

        Assert.True(consumed);
        Assert.Equal(HunterBalanceOptions.Defaults.SuperRageDurationSeconds, rage.Snapshot.RemainingSeconds);
    }

    [Fact]
    public void Hunter_SuperRage_CountsHeroHits_ReachesBonus()
    {
        var (events, game, rage) = Create(crestId: "hunter", health: 1, maxHealth: 1);
        events.Publish(new CrestChangedEvent("none", "hunter"));
        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);

        for (var i = 0; i < 6; i++)
        {
            events.PublishEnemyDamageResolved(new AttackEvent(
                i + 1, 1, 10 + i, AttackKind.Normal, "enemy.damage.Nail", 10, IsHeroDamage: true));
        }

        Assert.Equal(6, rage.Snapshot.AttackCount);
        Assert.Equal(1, rage.Snapshot.BonusCount);
    }

    [Fact]
    public void Hunter_Damage_KeepsBonusAndSuperRage()
    {
        var (events, _, rage) = Create(crestId: "hunter", health: 1, maxHealth: 1);
        events.Publish(new CrestChangedEvent("none", "hunter"));
        for (var i = 0; i < 6; i++)
        {
            events.PublishEnemyDamageResolved(new AttackEvent(
                i + 1, 1, 10 + i, AttackKind.Normal, "enemy.damage.Nail", 10, IsHeroDamage: true));
        }
        Assert.Equal(1, rage.Snapshot.BonusCount);

        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);
        Assert.Equal(1, rage.Snapshot.BonusCount);
        Assert.Equal(6, rage.Snapshot.AttackCount);
    }

    [Fact]
    public void ManualSuperRage_SetsMaxHealthToOne_AndRestoresOnExit()
    {
        var (events, game, rage) = Create(crestId: "hunter", health: 1, maxHealth: 5);
        events.Publish(new CrestChangedEvent("none", "hunter"));
        Assert.Equal(RageMode.Rage, rage.CurrentMode);

        rage.SetManualSuperRageRequested(true);
        rage.Tick(0);

        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);
        Assert.Equal(1, game.MaxHealth);
        Assert.Contains(1, game.MaxHealthProjections);

        game.CurrentHealth = 5;
        rage.Tick(0);

        Assert.Equal(RageMode.None, rage.CurrentMode);
        Assert.Equal(5, game.MaxHealth);
        Assert.Contains((int?)null, game.MaxHealthProjections);
    }

    [Fact]
    public void Death_RestoresMaxHealthProjection()
    {
        var (events, game, rage) = Create(crestId: "hunter", health: 1, maxHealth: 5);
        events.Publish(new CrestChangedEvent("none", "hunter"));
        rage.SetManualSuperRageRequested(true);
        rage.Tick(0);
        Assert.Equal(1, game.MaxHealth);

        game.CurrentHealth = 0;
        events.PublishPlayerDied();

        Assert.Equal(RageMode.None, rage.CurrentMode);
        Assert.Equal(5, game.MaxHealth);
        Assert.Contains((int?)null, game.MaxHealthProjections);
    }

    [Fact]
    public void AutoSuperRage_OnlyOnMaxHealthChange()
    {
        var (_, game, rage) = Create(crestId: "none", health: 1, maxHealth: 1);
        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);

        rage.Tick(10.1); // 到期退出并收敛回普通亡怒（自动重进被抑制）
        Assert.Equal(RageMode.Rage, rage.CurrentMode);
        rage.Tick(0);
        Assert.Equal(RageMode.Rage, rage.CurrentMode);

        game.MaxHealth = 3;
        rage.Tick(0);
        Assert.Equal(RageMode.Rage, rage.CurrentMode);

        game.MaxHealth = 1;
        rage.Tick(0);
        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);
    }

    [Fact]
    public void BenchRested_ResetsToNone()
    {
        var (events, game, rage) = Create(crestId: "hunter", health: 1, maxHealth: 1);
        events.Publish(new CrestChangedEvent("none", "hunter"));
        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);

        game.CurrentHealth = 5;
        events.PublishBenchRested();

        Assert.Equal(RageMode.None, rage.CurrentMode);
    }

    [Fact]
    public void RageToolUnequip_ExitsRageImmediately()
    {
        var rageToolEquipped = true;
        var (events, game, rage) = Create(
            crestId: "hunter",
            health: 1,
            maxHealth: 1,
            isRageToolEquipped: () => rageToolEquipped);
        events.Publish(new CrestChangedEvent("none", "hunter"));
        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);

        rageToolEquipped = false;
        events.PublishToolEquipsChanged();

        Assert.Equal(RageMode.None, rage.CurrentMode);
    }

    [Fact]
    public void RageToolEquipped_ToolChangeDoesNotReset()
    {
        var rageToolEquipped = true;
        var (events, _, rage) = Create(
            crestId: "hunter",
            health: 1,
            maxHealth: 1,
            isRageToolEquipped: () => rageToolEquipped);
        events.Publish(new CrestChangedEvent("none", "hunter"));
        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);

        events.PublishToolEquipsChanged();

        Assert.Equal(RageMode.SuperRage, rage.CurrentMode);
    }
}
