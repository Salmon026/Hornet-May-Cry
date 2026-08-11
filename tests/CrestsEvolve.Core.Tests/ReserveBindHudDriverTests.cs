using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ReserveBindHudDriverTests
{
    private static (
        GameEventHub Events,
        StatusIconLedger Ledger,
        ReserveBindHudDriver Driver,
        ToolLevelService Levels) Create(
        bool equipped = true,
        int level = 2,
        bool whiteSlot = false)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(
            StatusIconDefaults.ToolKey(ReserveBindHudDriver.ToolName),
            ReserveBindHudDriver.IconOwner,
            3));
        var options = new ReserveBindOptions(true);
        var levels = new ToolLevelService();
        levels.SetLevel(ReserveBindHudDriver.ToolName, level);
        var driver = new ReserveBindHudDriver(
            log, events, ledger, options,
            () => equipped,
            levels,
            () => whiteSlot);
        driver.Start();
        return (events, ledger, driver, levels);
    }

    private static StatusIconValue Icon(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == StatusIconDefaults.ToolKey(ReserveBindHudDriver.ToolName));

    [Fact]
    public void Equip_MaxAndCurrentFollowLevel()
    {
        var (_, ledger, driver, _) = Create(level: 2);

        var icon = Icon(ledger);
        Assert.True(icon.Visible);
        Assert.Equal(6, icon.Max);
        Assert.Equal(3, icon.Current);
        Assert.Null(icon.ColorOverride);
        driver.Dispose();
    }

    [Fact]
    public void TryRestore_DecrementsCharges()
    {
        var (_, ledger, driver, _) = Create(level: 3);

        Assert.True(driver.TryRestore());
        Assert.Equal(2, Icon(ledger).Current);
        driver.Dispose();
    }

    [Fact]
    public void TryRestore_AtZero_ReturnsFalse()
    {
        var (_, ledger, driver, _) = Create(level: 1);

        Assert.True(driver.TryRestore());
        Assert.True(driver.TryRestore());
        Assert.True(driver.TryRestore());
        Assert.False(driver.TryRestore());
        Assert.Equal(0, Icon(ledger).Current);
        driver.Dispose();
    }

    [Fact]
    public void Bench_ResetsToLevel()
    {
        var (events, ledger, driver, _) = Create(level: 2);
        driver.TryRestore();
        driver.TryRestore();
        driver.TryRestore();
        Assert.Equal(0, Icon(ledger).Current);

        events.PublishBenchRested();

        Assert.Equal(3, Icon(ledger).Current);
        driver.Dispose();
    }

    [Fact]
    public void EnemyKilledInWhiteSlot_IncrementsUpToLevel()
    {
        var (events, ledger, driver, _) = Create(level: 1, whiteSlot: true);
        driver.TryRestore();
        driver.TryRestore();
        driver.TryRestore();
        Assert.Equal(0, Icon(ledger).Current);

        events.Publish(new EnemyKilledEvent(1, "test-enemy"));

        Assert.Equal(1, Icon(ledger).Current);

        events.Publish(new EnemyKilledEvent(2, "test-enemy-2"));
        Assert.Equal(2, Icon(ledger).Current);
        driver.Dispose();
    }

    [Fact]
    public void EnemyKilledOutsideWhiteSlot_DoesNotIncrement()
    {
        var (events, ledger, driver, _) = Create(level: 1, whiteSlot: false);
        driver.TryRestore();

        events.Publish(new EnemyKilledEvent(1, "test-enemy"));

        Assert.Equal(2, Icon(ledger).Current);
        driver.Dispose();
    }

    [Fact]
    public void Unequip_Hides()
    {
        var (events, ledger, driver, _) = Create(equipped: false);

        events.PublishToolEquipsChanged();

        Assert.False(Icon(ledger).Visible);
        Assert.Equal(0, Icon(ledger).Current);
        driver.Dispose();
    }

    [Fact]
    public void LevelChange_ResetsInitialCharges()
    {
        var (_, ledger, driver, levels) = Create(level: 2);
        driver.TryRestore();
        Assert.Equal(2, Icon(ledger).Current);

        levels.SetLevel(ReserveBindHudDriver.ToolName, 3);

        Assert.Equal(3, Icon(ledger).Current);
        Assert.Equal(6, Icon(ledger).Max);
        driver.Dispose();
    }
}
