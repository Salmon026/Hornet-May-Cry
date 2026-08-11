using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class FireBladeDriverTests
{
    private static ReaperFireBladeOptions Options(bool enabled = true) =>
        new(enabled, 0.20, 0.30, 0.27, 0.30, 0.25, 3.0, 3.0, 10.0, true);

    private static AttackEvent Attack(AttackKind kind = AttackKind.Normal, double damage = 10) =>
        new(1, 2, 3, kind, "test", damage);

    private static (
        GameEventHub Events,
        StatusIconLedger Ledger,
        FireBladeDriver Driver,
        FakeClock Clock,
        List<double> Explosions,
        List<int> FireVisuals) Create(
        bool enabled = true,
        string crestId = "reaper")
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(FireBladeDriver.IconKey, FireBladeDriver.IconOwner, 3));
        var clock = new FakeClock();
        var explosions = new List<double>();
        var fireVisuals = new List<int>();
        var gate = new PassiveGate("reaper", PassiveCrestIds.Reaper);
        var driver = new FireBladeDriver(
            log, events, ledger, clock, Options(enabled), gate,
            damage => { explosions.Add(damage); return true; },
            () => fireVisuals.Add(1));
        PassiveEffects.SetPassivesActive(true);
        if (string.Equals(crestId, "reaper", System.StringComparison.OrdinalIgnoreCase))
        {
            gate.Update("reaper", true);
        }
        driver.Start(crestId);
        return (events, ledger, driver, clock, explosions, fireVisuals);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == FireBladeDriver.IconKey).Current;

    [Fact]
    public void OutsideWindow_NoLayers()
    {
        var (events, ledger, driver, clock, _, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.1);
        events.Publish(new SkillUseEvent("input.skill", "cast"));

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void BroadWindow_GainsOneLayer()
    {
        var (events, ledger, driver, clock, _, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.25);
        events.Publish(new SkillUseEvent("input.skill", "cast"));

        Assert.Equal(1, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void PreciseWindow_GainsThreeLayers()
    {
        var (events, ledger, driver, clock, _, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));

        Assert.Equal(3, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Layers_ClampAtThree()
    {
        var (events, ledger, driver, clock, _, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));
        Assert.Equal(3, Current(ledger));

        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));

        Assert.Equal(3, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void DamageMultiplier_SnapshotSurvivesConsumption()
    {
        var (events, _, driver, clock, explosions, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));
        Assert.Equal(3, driver.Layers);

        events.PublishAttackStarted();
        Assert.Equal(1.5, driver.CurrentAttackMultiplier);

        events.Publish(Attack(AttackKind.Dash));

        Assert.Equal(0, driver.Layers);
        Assert.Equal(1.5, driver.CurrentAttackMultiplier);
        var explosion = Assert.Single(explosions);
        Assert.Equal(30.0, explosion);
        driver.Dispose();
    }

    [Fact]
    public void NormalAttack_ConsumesOneLayer_NoExplosion()
    {
        var (events, ledger, driver, clock, explosions, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));
        Assert.Equal(3, Current(ledger));

        events.Publish(Attack());

        Assert.Equal(2, Current(ledger));
        Assert.Empty(explosions);
        driver.Dispose();
    }

    [Fact]
    public void DashOrCharge_AtThreeLayers_ConsumesAllAndExplodes()
    {
        var (events, ledger, driver, clock, explosions, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));

        events.Publish(Attack(AttackKind.Charge, damage: 10));

        Assert.Equal(0, Current(ledger));
        var explosion = Assert.Single(explosions);
        Assert.Equal(30.0, explosion);
        driver.Dispose();
    }

    [Fact]
    public void DashOrCharge_BelowThreeLayers_DoesNotConsume()
    {
        var (events, ledger, driver, clock, explosions, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.25);
        events.Publish(new SkillUseEvent("input.skill", "cast"));
        Assert.Equal(1, Current(ledger));

        events.Publish(Attack(AttackKind.Dash));

        Assert.Equal(1, Current(ledger));
        Assert.Empty(explosions);
        driver.Dispose();
    }

    [Fact]
    public void Parry_AtThreeLayers_ConsumesAllAndExplodes()
    {
        var (events, ledger, driver, clock, explosions, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));

        events.PublishParried();

        Assert.Equal(0, Current(ledger));
        var explosion = Assert.Single(explosions);
        Assert.Equal(10.0, explosion);
        driver.Dispose();
    }

    [Fact]
    public void Parry_BelowThreeLayers_DoesNotConsume()
    {
        var (events, ledger, driver, clock, explosions, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.25);
        events.Publish(new SkillUseEvent("input.skill", "cast"));

        events.PublishParried();

        Assert.Equal(1, Current(ledger));
        Assert.Empty(explosions);
        driver.Dispose();
    }

    [Fact]
    public void NotReaper_NoLayers()
    {
        var (events, ledger, driver, clock, _, _) = Create(crestId: "hunter");
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void LifecycleEvents_ClearLayers()
    {
        var (events, ledger, driver, clock, _, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));
        Assert.Equal(3, Current(ledger));

        events.PublishBenchRested();
        Assert.Equal(0, Current(ledger));

        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));
        events.PublishPlayerDied();
        Assert.Equal(0, Current(ledger));

        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));
        events.PublishSceneChanged("test_scene");
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void GateClosed_ClearsLayers()
    {
        var (events, ledger, driver, clock, _, _) = Create();
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));
        Assert.Equal(3, Current(ledger));

        driver.Gate.Update("hunter", true);

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void FireVisual_OnlyWhenLayersPresent()
    {
        var (events, _, driver, clock, _, fireVisuals) = Create();
        events.PublishAttackStarted();
        Assert.Empty(fireVisuals);

        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));
        events.PublishAttackStarted();

        Assert.Single(fireVisuals);
        driver.Dispose();
    }

    [Fact]
    public void Disabled_NoLayers()
    {
        var (events, ledger, driver, clock, _, _) = Create(enabled: false);
        events.PublishAttackStarted();
        clock.Advance(0.28);
        events.Publish(new SkillUseEvent("input.skill", "cast"));

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }
}
