using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class FracturedMaskHudDriverTests
{
    private static (
        GameEventHub Events,
        StatusIconLedger Ledger,
        FracturedMaskHudDriver Driver,
        ToolLevelService Levels) Create(
        bool equipped = true,
        int level = 2,
        bool whiteSlot = false)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(
            StatusIconDefaults.ToolKey(FracturedMaskHudDriver.ToolName),
            FracturedMaskHudDriver.IconOwner,
            6));
        var options = new FracturedMaskOptions(true, 6);
        var levels = new ToolLevelService();
        levels.SetLevel(FracturedMaskHudDriver.ToolName, level);
        var driver = new FracturedMaskHudDriver(
            log, events, ledger, options,
            () => equipped,
            levels,
            () => whiteSlot);
        driver.Start();
        return (events, ledger, driver, levels);
    }

    private static StatusIconValue Icon(StatusIconLedger ledger) =>
        ledger.Snapshot().Icons.Single(i => i.Key == StatusIconDefaults.ToolKey(FracturedMaskHudDriver.ToolName));

    [Fact]
    public void Equip_SetsInitialFromLevel_RedSix()
    {
        var (_, ledger, driver, _) = Create(level: 2);

        var icon = Icon(ledger);
        Assert.True(icon.Visible);
        Assert.Equal(6, icon.Max);
        Assert.Equal(3, icon.Current);
        Assert.Equal(StatusIconDefaults.RedColor, icon.ColorOverride);
        driver.Dispose();
    }

    [Fact]
    public void TryRepair_DecrementsCharges()
    {
        var (_, ledger, driver, _) = Create(level: 3);

        Assert.True(driver.TryRepair());
        Assert.Equal(2, Icon(ledger).Current);
        Assert.True(Icon(ledger).Visible);
        driver.Dispose();
    }

    [Fact]
    public void TryRepair_AtOne_ReturnsFalseAndHides()
    {
        var (_, ledger, driver, _) = Create(level: 1);

        Assert.True(driver.TryRepair());
        Assert.True(driver.TryRepair());
        Assert.False(driver.TryRepair());
        Assert.Equal(0, Icon(ledger).Current);
        Assert.False(Icon(ledger).Visible);
        driver.Dispose();
    }

    [Fact]
    public void Bench_ResetsToLevel()
    {
        var (events, ledger, driver, _) = Create(level: 2);
        driver.TryRepair();
        driver.TryRepair();
        driver.TryRepair();
        Assert.Equal(0, Icon(ledger).Current);

        events.PublishBenchRested();

        Assert.Equal(3, Icon(ledger).Current);
        driver.Dispose();
    }

    [Fact]
    public void EnemyKilledInWhiteSlot_Increments()
    {
        var (events, ledger, driver, _) = Create(level: 1, whiteSlot: true);
        Assert.True(driver.TryRepair());
        Assert.Equal(2, Icon(ledger).Current);

        events.Publish(new EnemyKilledEvent(1, "test-enemy"));

        Assert.Equal(3, Icon(ledger).Current);
        Assert.True(Icon(ledger).Visible);
        driver.Dispose();
    }

    [Fact]
    public void EnemyKilledOutsideWhiteSlot_DoesNotIncrement()
    {
        var (events, ledger, driver, _) = Create(level: 1, whiteSlot: false);
        Assert.True(driver.TryRepair());

        events.Publish(new EnemyKilledEvent(1, "test-enemy"));

        Assert.Equal(2, Icon(ledger).Current);
        Assert.True(Icon(ledger).Visible);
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
        driver.TryRepair();
        Assert.Equal(2, Icon(ledger).Current);

        levels.SetLevel(FracturedMaskHudDriver.ToolName, 3);

        Assert.Equal(3, Icon(ledger).Current);
        driver.Dispose();
    }
}
