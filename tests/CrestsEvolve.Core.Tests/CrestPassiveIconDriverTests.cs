using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class CrestPassiveIconDriverTests
{
    [Fact]
    public void Start_ShowsOnlyCurrentCrestIcon()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("hunter.conqueror", "hunter", 12));
        ledger.Register(new StatusIconDefinition("wanderer.combo", "wanderer", 6));
        var targets = new Dictionary<string, IReadOnlyList<(string Key, string Owner)>>(StringComparer.OrdinalIgnoreCase)
        {
            ["hunter"] = new[] { ("hunter.conqueror", "hunter") },
            ["wanderer"] = new[] { ("wanderer.combo", "wanderer") },
        };
        PassiveEffects.SetPassivesActive(true);
        var driver = new CrestPassiveIconDriver(events, ledger, targets, () => "hunter", () => true);

        driver.Start("hunter");

        Assert.True(IsVisible(ledger, "hunter.conqueror"));
        Assert.False(IsVisible(ledger, "wanderer.combo"));
        driver.Dispose();
    }

    [Fact]
    public void CrestChanged_SwitchesVisibility()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("hunter.conqueror", "hunter", 12));
        ledger.Register(new StatusIconDefinition("wanderer.combo", "wanderer", 6));
        var targets = new Dictionary<string, IReadOnlyList<(string Key, string Owner)>>(StringComparer.OrdinalIgnoreCase)
        {
            ["hunter"] = new[] { ("hunter.conqueror", "hunter") },
            ["wanderer"] = new[] { ("wanderer.combo", "wanderer") },
        };
        PassiveEffects.SetPassivesActive(true);
        var driver = new CrestPassiveIconDriver(events, ledger, targets, () => "hunter", () => true);
        driver.Start("hunter");

        events.Publish(new CrestChangedEvent("hunter", "wanderer"));

        Assert.False(IsVisible(ledger, "hunter.conqueror"));
        Assert.True(IsVisible(ledger, "wanderer.combo"));
        driver.Dispose();
    }

    [Fact]
    public void RealGameCrestIds_MapToIcons()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("hunter.conqueror", "hunter", 12));
        ledger.Register(new StatusIconDefinition("beast.enhancement", "beast", 10));
        ledger.Register(new StatusIconDefinition("architect.cycle", "architect", 10));
        ledger.Register(new StatusIconDefinition("shaman.cycle", "shaman", 10));
        var targets = new Dictionary<string, IReadOnlyList<(string Key, string Owner)>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Hunter_v2"] = new[] { ("hunter.conqueror", "hunter") },
            ["Warrior"] = new[] { ("beast.enhancement", "beast") },
            ["Toolmaster"] = new[] { ("architect.cycle", "architect") },
            ["Spell"] = new[] { ("shaman.cycle", "shaman") },
        };
        PassiveEffects.SetPassivesActive(true);
        var driver = new CrestPassiveIconDriver(events, ledger, targets, () => "Hunter_v2", () => true);

        driver.Start("Hunter_v2");
        Assert.True(IsVisible(ledger, "hunter.conqueror"));

        events.Publish(new CrestChangedEvent("Hunter_v2", "Warrior"));
        Assert.True(IsVisible(ledger, "beast.enhancement"));

        events.Publish(new CrestChangedEvent("Warrior", "Toolmaster"));
        Assert.True(IsVisible(ledger, "architect.cycle"));

        events.Publish(new CrestChangedEvent("Toolmaster", "Spell"));
        Assert.True(IsVisible(ledger, "shaman.cycle"));
        driver.Dispose();
    }

    [Fact]
    public void Reaper_MultipleIcons_ShowAndHideTogether()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("reaper.strong", "reaper-strong", 16));
        ledger.Register(new StatusIconDefinition("reaper.subblade", "reaper-subblade", 3));
        var targets = new Dictionary<string, IReadOnlyList<(string Key, string Owner)>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Reaper"] = new[]
            {
                ("reaper.strong", "reaper-strong"),
                ("reaper.subblade", "reaper-subblade"),
            },
        };
        PassiveEffects.SetPassivesActive(true);
        var driver = new CrestPassiveIconDriver(events, ledger, targets, () => "reaper", () => true);

        driver.Start("reaper");

        Assert.True(IsVisible(ledger, "reaper.strong"));
        Assert.True(IsVisible(ledger, "reaper.subblade"));

        events.Publish(new CrestChangedEvent("reaper", "hunter"));

        Assert.False(IsVisible(ledger, "reaper.strong"));
        Assert.False(IsVisible(ledger, "reaper.subblade"));
        driver.Dispose();
    }

    [Fact]
    public void PassiveToolUnequipped_HidesAllIcons()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("architect.cycle", "architect", 10));
        ledger.Register(new StatusIconDefinition("shaman.cycle", "shaman", 10));
        var targets = new Dictionary<string, IReadOnlyList<(string Key, string Owner)>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Toolmaster"] = new[] { ("architect.cycle", "architect") },
            ["Spell"] = new[] { ("shaman.cycle", "shaman") },
        };
        var passiveToolEquipped = true;
        PassiveEffects.SetPassivesActive(true);
        var driver = new CrestPassiveIconDriver(
            events, ledger, targets, () => "Toolmaster", () => passiveToolEquipped);
        driver.Start("Toolmaster");
        Assert.True(IsVisible(ledger, "architect.cycle"));

        // 即使静态 PassivesActive 还停留在旧值，直接查询被动工具佩戴也必须隐藏全部图标。
        PassiveEffects.SetPassivesActive(true);
        passiveToolEquipped = false;
        events.PublishToolEquipsChanged();

        Assert.False(IsVisible(ledger, "architect.cycle"));
        Assert.False(IsVisible(ledger, "shaman.cycle"));
        driver.Dispose();
    }

    private static bool IsVisible(StatusIconLedger ledger, string key) =>
        ledger.Snapshot().Icons.Single(i => i.Key == key).Visible;
}
