using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;
using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ToolEquipIconDriverTests
{
    private static (
        GameEventHub Events,
        StatusIconLedger Ledger,
        HashSet<string> Equipped,
        HashSet<string> WhiteSlot,
        ToolEquipIconDriver Driver,
        ToolLevelService Levels,
        ToolExclusiveCrests Exclusive) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        foreach (var tool in StatusIconDefaults.ToolIcons)
        {
            var key = StatusIconDefaults.ToolKey(tool.ToolName);
            ledger.Register(new StatusIconDefinition(key, "tool-equip", 3));
        }
        var equipped = new HashSet<string>(StringComparer.Ordinal);
        var whiteSlot = new HashSet<string>(StringComparer.Ordinal);
        var levels = new ToolLevelService();
        var exclusive = new ToolExclusiveCrests("wanderer");
        var driver = new ToolEquipIconDriver(
            log, events, ledger, name => equipped.Contains(name), name => whiteSlot.Contains(name), levels, exclusive, () => "wanderer");
        return (events, ledger, equipped, whiteSlot, driver, levels, exclusive);
    }

    private static (bool Visible, int Current) State(StatusIconLedger ledger, string key)
    {
        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        return (icon.Visible, icon.Current);
    }

    [Fact]
    public void Start_AllToolsHidden()
    {
        var (_, ledger, _, _, driver, _, _) = Create();
        driver.Start();

        var key = StatusIconDefaults.ToolKey("Longneedle");
        Assert.Equal((false, 0), State(ledger, key));
        driver.Dispose();
    }

    [Fact]
    public void EquipChanged_LevelOneToolHidden()
    {
        var (events, ledger, equipped, _, driver, _, _) = Create();
        driver.Start();
        equipped.Add("Longneedle");

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Longneedle");
        Assert.Equal((false, 0), State(ledger, key));
        driver.Dispose();
    }

    [Fact]
    public void Unequip_HidesTool()
    {
        var (events, ledger, equipped, _, driver, _, _) = Create();
        driver.Start();
        equipped.Add("Longneedle");
        events.PublishToolEquipsChanged();
        equipped.Clear();

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Longneedle");
        Assert.Equal((false, 0), State(ledger, key));
        driver.Dispose();
    }

    [Fact]
    public void EquippedTool_ShowsCurrentLevel()
    {
        var (events, ledger, equipped, _, driver, levels, _) = Create();
        driver.Start();
        equipped.Add("Longneedle");
        levels.SetLevel("Longneedle", 2);

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Longneedle");
        Assert.Equal((true, 2), State(ledger, key));
        driver.Dispose();
    }

    [Fact]
    public void LevelChange_RefreshesWithoutEquipEvent()
    {
        var (_, ledger, equipped, _, driver, levels, _) = Create();
        driver.Start();
        equipped.Add("Longneedle");

        levels.SetLevel("Longneedle", 2);

        var key = StatusIconDefaults.ToolKey("Longneedle");
        Assert.Equal((true, 2), State(ledger, key));
        driver.Dispose();
    }

    [Fact]
    public void LevelThree_ShowsThree()
    {
        var (events, ledger, equipped, _, driver, levels, _) = Create();
        driver.Start();
        equipped.Add("Longneedle");
        levels.SetLevel("Longneedle", 3);

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Longneedle");
        Assert.Equal((true, 3), State(ledger, key));
        driver.Dispose();
    }

    [Fact]
    public void ExclusiveWhiteTool_ShownAtLevelOne()
    {
        var (events, ledger, equipped, _, driver, _, exclusive) = Create();
        driver.Start();
        equipped.Add("Longneedle");
        exclusive.Bind("Longneedle", "wanderer");

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Longneedle");
        Assert.Equal((true, 1), State(ledger, key));
        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.Equal(ToolCatalog.WhiteColor, icon.ColorOverride);
        driver.Dispose();
    }

    [Fact]
    public void BlueYellowToolInWhiteSlot_ShownAtLevelOneWithWhiteColor()
    {
        var (events, ledger, equipped, whiteSlot, driver, _, _) = Create();
        driver.Start();
        equipped.Add("Longneedle");
        whiteSlot.Add("Longneedle");

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Longneedle");
        Assert.Equal((true, 1), State(ledger, key));
        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.Equal(ToolCatalog.WhiteColor, icon.ColorOverride);
        driver.Dispose();
    }

    [Fact]
    public void QuickSlingInWhiteSlot_ShownAtLevelOneWithWhiteColor()
    {
        var (events, ledger, equipped, whiteSlot, driver, _, _) = Create();
        driver.Start();
        equipped.Add("Quick Sling");
        whiteSlot.Add("Quick Sling");

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Quick Sling");
        Assert.Equal((true, 1), State(ledger, key));
        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.Equal(ToolCatalog.WhiteColor, icon.ColorOverride);
        driver.Dispose();
    }

    [Fact]
    public void WhiteTool_ShownAtBaseLevelOne()
    {
        var (events, ledger, equipped, _, driver, _, _) = Create();
        driver.Start();
        equipped.Add("Fury of the Fallen");

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Fury of the Fallen");
        Assert.Equal((true, 1), State(ledger, key));
        driver.Dispose();
    }

    [Fact]
    public void WhiteTool_NotBoostedByTemporaryOffset()
    {
        var (events, ledger, equipped, _, driver, levels, _) = Create();
        driver.Start();
        equipped.Add("Fury of the Fallen");
        levels.SetOffset("test", 3);

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Fury of the Fallen");
        Assert.Equal((true, 1), State(ledger, key));
        driver.Dispose();
    }

    [Fact]
    public void DiceIcon_IsNotTouchedByToolEquipDriver()
    {
        var (events, ledger, equipped, _, driver, _, _) = Create();
        driver.Start();
        equipped.Add("Magnetite Dice");

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey("Magnetite Dice");
        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.Null(icon.ColorOverride);
        Assert.Equal(0, icon.Current);
        driver.Dispose();
    }

    [Fact]
    public void FracturedMask_IsNotTouchedByToolEquipDriver()
    {
        var (events, ledger, equipped, _, driver, _, _) = Create();
        driver.Start();
        equipped.Add(FracturedMaskHudDriver.ToolName);

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey(FracturedMaskHudDriver.ToolName);
        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.Null(icon.ColorOverride);
        Assert.Equal(0, icon.Current);
        driver.Dispose();
    }

    [Fact]
    public void ReserveBind_IsNotTouchedByToolEquipDriver()
    {
        var (events, ledger, equipped, _, driver, _, _) = Create();
        driver.Start();
        equipped.Add(ReserveBindHudDriver.ToolName);

        events.PublishToolEquipsChanged();

        var key = StatusIconDefaults.ToolKey(ReserveBindHudDriver.ToolName);
        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.Null(icon.ColorOverride);
        Assert.Equal(0, icon.Current);
        driver.Dispose();
    }
}
