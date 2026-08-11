using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ReaperStrongAttackDriverTests
{
    private sealed class State
    {
        public bool Mode;
        public float Seconds = 16f;
    }

    private static ReaperStrongOptions Options(bool enabled = true) =>
        new(enabled, 4.0, 7.0, 0.15, 0.50, 0.35, true);

    private static (GameEventHub Events, StatusIconLedger Ledger, ReaperStrongAttackDriver Driver, State State, FakeClock Clock) Create(
        bool enabled = true,
        Action<float>? addDuration = null,
        Action? clearDuration = null)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(ReaperStrongAttackDriver.IconKey, ReaperStrongAttackDriver.IconOwner, 16));
        var state = new State();
        var clock = new FakeClock();
        var gate = new PassiveGate("reaper", PassiveCrestIds.Reaper);
        gate.Update("reaper", true);
        var driver = new ReaperStrongAttackDriver(
            log, events, ledger, gate, () => state.Mode, () => state.Seconds, Options(enabled), clock,
            addDuration: addDuration, clearDuration: clearDuration);
        PassiveEffects.SetPassivesActive(true);
        return (events, ledger, driver, state, clock);
    }

    private static int Current(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == ReaperStrongAttackDriver.IconKey).Current;

    private static bool Visible(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == ReaperStrongAttackDriver.IconKey).Visible;

    private static int Max(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == ReaperStrongAttackDriver.IconKey).Max;

    [Fact]
    public void Start_WithoutEnhancement_HiddenAndZero()
    {
        var (_, ledger, driver, _, _) = Create();
        driver.Start();

        Assert.False(Visible(ledger));
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void EnterEnhancement_ShowsCeilingOfRemainingSeconds()
    {
        var (_, ledger, driver, state, _) = Create();
        driver.Start();
        state.Mode = true;
        state.Seconds = 7.4f;

        driver.Tick(0);

        Assert.True(Visible(ledger));
        Assert.Equal(8, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Countdown_DynamicMaxShowsTwenty()
    {
        var (_, ledger, driver, state, _) = Create();
        driver.Start();
        state.Mode = true;
        state.Seconds = 20.0f;

        driver.Tick(0);

        Assert.Equal(20, Current(ledger));
        Assert.Equal(20, Max(ledger));
        driver.Dispose();
    }

    [Fact]
    public void BindCompleted_WhileEnhanced_StacksDurationAndMax()
    {
        var state = new State { Mode = true, Seconds = 10f };
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(ReaperStrongAttackDriver.IconKey, ReaperStrongAttackDriver.IconOwner, 10));
        var clock = new FakeClock();
        var gate = new PassiveGate("reaper", PassiveCrestIds.Reaper);
        gate.Update("reaper", true);
        var driver = new ReaperStrongAttackDriver(
            log, events, ledger, gate, () => state.Mode, () => state.Seconds, Options(), clock,
            addDuration: seconds => state.Seconds += seconds,
            clearDuration: () => { });
        PassiveEffects.SetPassivesActive(true);
        driver.Start();
        driver.Tick(0);

        Assert.Equal(10, Current(ledger));
        Assert.Equal(10, Max(ledger));

        events.PublishBindCompleted();

        Assert.Equal(17, Current(ledger));
        Assert.Equal(17, Max(ledger));
        driver.Dispose();
    }

    [Fact]
    public void DropRateWindow_ActiveOnlyFirstFourSeconds()
    {
        var (_, _, driver, state, clock) = Create();
        driver.Start();
        state.Mode = true;
        driver.Tick(0);
        Assert.True(driver.IsDropRateOverrideActive);

        clock.Advance(3.9);
        Assert.True(driver.IsDropRateOverrideActive);

        clock.Advance(0.3);
        Assert.False(driver.IsDropRateOverrideActive);
        driver.Dispose();
    }

    [Fact]
    public void DropRateWindow_NotEnhanced_False()
    {
        var (_, _, driver, _, _) = Create();
        driver.Start();

        Assert.False(driver.IsDropRateOverrideActive);
        driver.Dispose();
    }

    [Fact]
    public void BindCompleted_WhileEnhanced_ResetsDropRateWindow()
    {
        var (events, _, driver, state, clock) = Create();
        driver.Start();
        state.Mode = true;
        driver.Tick(0);
        Assert.True(driver.IsDropRateOverrideActive);

        clock.Advance(4.2);
        Assert.False(driver.IsDropRateOverrideActive);

        events.PublishBindCompleted();
        Assert.True(driver.IsDropRateOverrideActive);

        clock.Advance(3.9);
        Assert.True(driver.IsDropRateOverrideActive);

        clock.Advance(0.3);
        Assert.False(driver.IsDropRateOverrideActive);
        driver.Dispose();
    }

    [Fact]
    public void BindCompleted_NotEnhanced_DoesNothing()
    {
        var (events, ledger, driver, state, _) = Create();
        driver.Start();

        events.PublishBindCompleted();

        Assert.False(Visible(ledger));
        Assert.False(driver.IsDropRateOverrideActive);
        driver.Dispose();
    }

    [Fact]
    public void EnhancementEnd_ClearsAndHides()
    {
        var (_, ledger, driver, state, _) = Create();
        driver.Start();
        state.Mode = true;
        driver.Tick(0);
        Assert.True(Visible(ledger));

        state.Mode = false;
        driver.Tick(0);

        Assert.False(Visible(ledger));
        Assert.Equal(0, Current(ledger));
        driver.Dispose();
    }

    [Fact]
    public void GateClosed_Resets()
    {
        var (_, ledger, driver, state, _) = Create();
        driver.Start();
        state.Mode = true;
        driver.Tick(0);

        driver.Gate.Update("hunter", true);

        Assert.False(Visible(ledger));
        Assert.False(driver.IsDropRateOverrideActive);
        driver.Dispose();
    }

    [Fact]
    public void BenchDeathAndScene_Clear()
    {
        var (events, ledger, driver, state, _) = Create();
        driver.Start();
        state.Mode = true;
        driver.Tick(0);
        Assert.True(Visible(ledger));

        events.PublishBenchRested();
        Assert.False(Visible(ledger));

        state.Mode = true;
        driver.Tick(0);
        events.PublishPlayerDied();
        Assert.False(Visible(ledger));

        state.Mode = true;
        driver.Tick(0);
        events.PublishSceneChanged("test_scene");
        Assert.False(Visible(ledger));
        driver.Dispose();
    }

    [Fact]
    public void Disabled_DoesNothing()
    {
        var (_, ledger, driver, state, _) = Create(enabled: false);
        driver.Start();
        state.Mode = true;
        state.Seconds = 10f;

        driver.Tick(0);

        Assert.False(Visible(ledger));
        Assert.False(driver.IsDropRateOverrideActive);
        driver.Dispose();
    }
}
