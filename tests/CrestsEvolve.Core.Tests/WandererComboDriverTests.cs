using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class WandererComboDriverTests
{
    private static AttackEvent Damage(AttackKind kind = AttackKind.Normal) =>
        new(1, 2, 3, kind, "test." + kind, 10, 0, false);

    private static (
        GameEventHub Events,
        StatusIconLedger Ledger,
        FakeClock Clock,
        WandererComboDriver Driver,
        WandererEnhancementState Enhancement,
        PassiveGate Gate) Create(bool resetOnHeal = true, bool resetOnDamage = false)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(WandererComboDriver.IconKey, WandererComboDriver.IconOwner, 6));
        var clock = new FakeClock();
        var enhancement = new WandererEnhancementState(registerAsCurrent: false);
        var options = new WandererPassiveOptions(true, 6, 0.06, 1.25, 6.0, 6.0, resetOnHeal, resetOnDamage);
        var gate = new PassiveGate("wanderer", PassiveCrestIds.Wanderer);
        var driver = new WandererComboDriver(log, events, ledger, clock, enhancement, options, gate);
        PassiveEffects.SetPassivesActive(true);
        return (events, ledger, clock, driver, enhancement, gate);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == WandererComboDriver.IconKey).Current;

    [Fact]
    public void NonSpellDamage_IncrementsLedger()
    {
        var (events, ledger, _, driver, _, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");

        events.PublishEnemyDamageResolved(Damage(AttackKind.Normal));
        events.PublishEnemyDamageResolved(Damage(AttackKind.Charge));
        events.PublishEnemyDamageResolved(Damage(AttackKind.Dash));
        events.PublishEnemyDamageResolved(Damage(AttackKind.Projectile));
        events.PublishEnemyDamageResolved(Damage(AttackKind.Additional));

        Assert.Equal(5, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void SpellDamage_Ignored()
    {
        var (events, ledger, _, driver, _, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");

        events.PublishEnemyDamageResolved(Damage(AttackKind.Normal) with { SourceTag = "enemy.damage.Spell" });

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void ChargeAttack_FiveSegments_AddFiveLayers()
    {
        var (events, ledger, _, driver, enhancement, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");

        for (var i = 0; i < 5; i++)
        {
            events.PublishEnemyDamageResolved(new AttackEvent(100, 1, 2, AttackKind.Charge, "enemy.damage.Heavy", 10));
        }

        Assert.Equal(5, Current(ledger));
        Assert.False(enhancement.IsEnhanced);
        driver.Dispose();
    }

    [Fact]
    public void CrossStitch_FourSegments_AddFourLayers()
    {
        var (events, ledger, _, driver, _, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");

        for (var i = 0; i < 4; i++)
        {
            events.PublishEnemyDamageResolved(new AttackEvent(200, 1, 2, AttackKind.Skill, "enemy.damage.Spell", 10));
        }

        Assert.Equal(4, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void NonHeroDamage_IsIgnored()
    {
        var (events, ledger, _, driver, _, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");

        events.PublishEnemyDamageResolved(Damage() with { IsHeroDamage = false });

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void MaxSix_CapsLayers()
    {
        var (events, ledger, _, driver, _, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");

        for (var i = 0; i < 8; i++) events.PublishEnemyDamageResolved(Damage());

        Assert.Equal(6, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Decay_RemovesOneLayerEverySixSeconds()
    {
        var (events, ledger, clock, driver, _, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");
        events.PublishEnemyDamageResolved(Damage());
        events.PublishEnemyDamageResolved(Damage());
        events.PublishEnemyDamageResolved(Damage());
        Assert.Equal(3, Current(ledger));

        clock.Advance(6.1);
        driver.Tick();
        Assert.Equal(2, Current(ledger));

        clock.Advance(6.1);
        driver.Tick();
        Assert.Equal(1, Current(ledger));

        clock.Advance(6.1);
        driver.Tick();
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Damage_RefreshesDecayCooldown()
    {
        var (events, ledger, clock, driver, _, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");
        events.PublishEnemyDamageResolved(Damage());

        clock.Advance(5.9);
        events.PublishEnemyDamageResolved(Damage());
        Assert.Equal(2, Current(ledger));

        clock.Advance(10.1);
        driver.Tick();
        Assert.Equal(1, Current(ledger));

        clock.Advance(2.0);
        driver.Tick();
        Assert.Equal(0, Current(ledger));

        events.PublishEnemyDamageResolved(Damage());
        Assert.Equal(1, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void NotWanderer_DoesNotIncrement()
    {
        var (events, ledger, _, driver, _, _) = Create();
        driver.Start("hunter");

        events.PublishEnemyDamageResolved(Damage());

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void CrestSwitchAway_Resets()
    {
        var (events, ledger, _, driver, _, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");
        events.PublishEnemyDamageResolved(Damage());
        Assert.Equal(1, Current(ledger));

        gate.Update("hunter", true);

        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void AttackToSix_SetsEnhancementTrue()
    {
        var (events, ledger, _, driver, enhancement, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");

        for (var i = 0; i < 6; i++) events.PublishEnemyDamageResolved(Damage());

        Assert.Equal(6, Current(ledger));
        Assert.True(enhancement.IsEnhanced);
        driver.Dispose();
    }

    [Fact]
    public void Heal_DoesNotResetCombo()
    {
        var (events, ledger, _, driver, enhancement, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");
        for (var i = 0; i < 6; i++) events.PublishEnemyDamageResolved(Damage());
        Assert.True(enhancement.IsEnhanced);

        events.PublishResolved(new HealEvent(1, 1, "test.heal"));

        Assert.Equal(6, Current(ledger));
        Assert.True(enhancement.IsEnhanced);
        driver.Dispose();
    }

    [Fact]
    public void Damage_DoesNotResetCombo()
    {
        var (events, ledger, _, driver, enhancement, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");
        for (var i = 0; i < 6; i++) events.PublishEnemyDamageResolved(Damage());
        Assert.True(enhancement.IsEnhanced);

        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        Assert.Equal(6, Current(ledger));
        Assert.True(enhancement.IsEnhanced);
        driver.Dispose();
    }

    [Fact]
    public void IoniaUnequip_ResetsCombo()
    {
        var (events, ledger, _, driver, enhancement, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");
        for (var i = 0; i < 3; i++) events.PublishEnemyDamageResolved(Damage());
        Assert.Equal(3, Current(ledger));

        gate.Update("wanderer", false);

        Assert.Equal(0, Current(ledger));
        Assert.False(enhancement.IsEnhanced);
        driver.Dispose();
    }

    [Fact]
    public void BenchAndScene_DoNotReset_DeathResets()
    {
        var (events, ledger, _, driver, _, gate) = Create();
        gate.Update("wanderer", true);
        driver.Start("wanderer");
        events.PublishEnemyDamageResolved(Damage());
        events.PublishBenchRested();
        Assert.Equal(1, Current(ledger));

        events.PublishEnemyDamageResolved(Damage());
        events.PublishSceneChanged("test-scene");
        Assert.Equal(2, Current(ledger));

        events.PublishPlayerDied();
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }
}
