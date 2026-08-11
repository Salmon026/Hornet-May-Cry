using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class WhiteCharmLevelDriverTests
{
    private static (GameEventHub Events, ToolLevelService Levels, WhiteCharmLevelDriver Driver, HashSet<string> Equipped) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var levels = new ToolLevelService();
        var equipped = new HashSet<string>(StringComparer.Ordinal);
        var driver = new WhiteCharmLevelDriver(log, events, levels, name => equipped.Contains(name));
        driver.Start();
        return (events, levels, driver, equipped);
    }

    [Fact]
    public void NoneEquipped_NoOffsets()
    {
        var (_, levels, driver, _) = Create();

        Assert.Equal(1, levels.EffectiveLevel("Longneedle"));
        Assert.Equal(1, levels.EffectiveLevel("Compass"));
        driver.Dispose();
    }

    [Fact]
    public void Kingsoul_BoostsOnlyBlueTools()
    {
        var (events, levels, driver, equipped) = Create();
        levels.SetLevel("Longneedle", 2);
        levels.SetLevel("Compass", 2);
        equipped.Add("Kingsoul");

        events.PublishToolEquipsChanged();

        Assert.Equal(3, levels.EffectiveLevel("Longneedle"));
        Assert.Equal(2, levels.EffectiveLevel("Compass"));
        driver.Dispose();
    }

    [Fact]
    public void Weaversong_BoostsOnlyYellowTools()
    {
        var (events, levels, driver, equipped) = Create();
        levels.SetLevel("Longneedle", 2);
        levels.SetLevel("Compass", 2);
        equipped.Add("Weaversong");

        events.PublishToolEquipsChanged();

        Assert.Equal(2, levels.EffectiveLevel("Longneedle"));
        Assert.Equal(3, levels.EffectiveLevel("Compass"));
        driver.Dispose();
    }

    [Fact]
    public void VoidHeart_BoostsOnlyBlueTools()
    {
        var (events, levels, driver, equipped) = Create();
        levels.SetLevel("Longneedle", 2);
        levels.SetLevel("Compass", 2);
        equipped.Add("Void Heart");

        events.PublishToolEquipsChanged();

        Assert.Equal(3, levels.EffectiveLevel("Longneedle"));
        Assert.Equal(2, levels.EffectiveLevel("Compass"));
        driver.Dispose();
    }

    [Fact]
    public void Hiveblood_BoostsOnlyYellowTools()
    {
        var (events, levels, driver, equipped) = Create();
        levels.SetLevel("Longneedle", 2);
        levels.SetLevel("Compass", 2);
        equipped.Add("Hiveblood");

        events.PublishToolEquipsChanged();

        Assert.Equal(2, levels.EffectiveLevel("Longneedle"));
        Assert.Equal(3, levels.EffectiveLevel("Compass"));
        driver.Dispose();
    }

    [Fact]
    public void BothEquipped_BlueAndYellowEachPlusOne()
    {
        var (events, levels, driver, equipped) = Create();
        levels.SetLevel("Longneedle", 2);
        levels.SetLevel("Compass", 2);
        equipped.Add("Kingsoul");
        equipped.Add("Weaversong");

        events.PublishToolEquipsChanged();

        Assert.Equal(3, levels.EffectiveLevel("Longneedle"));
        Assert.Equal(3, levels.EffectiveLevel("Compass"));
        driver.Dispose();
    }

    [Fact]
    public void SameColorStacking_BlueAndYellowEachPlusTwo()
    {
        var (events, levels, driver, equipped) = Create();
        levels.SetLevel("Longneedle", 2);
        levels.SetLevel("Compass", 2);
        equipped.Add("Kingsoul");
        equipped.Add("Void Heart");
        equipped.Add("Weaversong");
        equipped.Add("Hiveblood");

        events.PublishToolEquipsChanged();

        Assert.Equal(3, levels.EffectiveLevel("Longneedle")); // 2 + 2 被 0~3 钳制
        Assert.Equal(3, levels.EffectiveLevel("Compass"));
        driver.Dispose();
    }

    [Fact]
    public void SameColorStacking_BaseOneGetsPlusTwo()
    {
        var (events, levels, driver, equipped) = Create();
        levels.SetLevel("Longneedle", 1);
        levels.SetLevel("Compass", 1);
        equipped.Add("Kingsoul");
        equipped.Add("Void Heart");
        equipped.Add("Weaversong");
        equipped.Add("Hiveblood");

        events.PublishToolEquipsChanged();

        Assert.Equal(3, levels.EffectiveLevel("Longneedle"));
        Assert.Equal(3, levels.EffectiveLevel("Compass"));
        driver.Dispose();
    }

    [Fact]
    public void Unequip_ResetsColorOffsets()
    {
        var (events, levels, driver, equipped) = Create();
        levels.SetLevel("Longneedle", 2);
        levels.SetLevel("Compass", 2);
        equipped.Add("Kingsoul");
        events.PublishToolEquipsChanged();
        Assert.Equal(3, levels.EffectiveLevel("Longneedle"));

        equipped.Clear();
        events.PublishToolEquipsChanged();

        Assert.Equal(2, levels.EffectiveLevel("Longneedle"));
        Assert.Equal(2, levels.EffectiveLevel("Compass"));
        driver.Dispose();
    }

    [Fact]
    public void Dispose_ClearsOffsets()
    {
        var (_, levels, driver, equipped) = Create();
        levels.SetLevel("Longneedle", 2);
        levels.SetLevel("Compass", 2);
        equipped.Add("Kingsoul");
        equipped.Add("Void Heart");
        equipped.Add("Weaversong");
        equipped.Add("Hiveblood");

        driver.Dispose();

        Assert.Equal(2, levels.EffectiveLevel("Longneedle"));
        Assert.Equal(2, levels.EffectiveLevel("Compass"));
    }
}
