using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ToolLevelServiceTests
{
    [Fact]
    public void DefaultLevel_IsOne()
    {
        var service = new ToolLevelService();
        Assert.Equal(1, service.GetLevel("Longneedle"));
    }

    [Fact]
    public void SetLevel_ClampsToOneToThree()
    {
        var service = new ToolLevelService();
        service.SetLevel("Longneedle", 5);
        Assert.Equal(3, service.GetLevel("Longneedle"));

        service.SetLevel("Longneedle", -1);
        Assert.Equal(1, service.GetLevel("Longneedle"));
    }

    [Fact]
    public void SetLevel_RaisesEvent()
    {
        var service = new ToolLevelService();
        var changes = new List<(string, int)>();
        service.LevelChanged += (name, level) => changes.Add((name, level));

        service.SetLevel("Longneedle", 2);

        Assert.Contains(("Longneedle", 2), changes);
    }

    [Fact]
    public void SetOffset_BySource_Stackable()
    {
        var service = new ToolLevelService();
        service.SetLevel("Longneedle", 1);

        service.SetOffset("white-charm", 1);
        service.SetOffset("hunter-conqueror", 1);

        Assert.Equal(1, service.GetOffset("white-charm"));
        Assert.Equal(1, service.GetOffset("hunter-conqueror"));
        Assert.Equal(2, service.TemporaryOffset);
        Assert.Equal(3, service.EffectiveLevel("Longneedle"));
    }

    [Fact]
    public void ClearOffset_RemovesOnlyThatSource()
    {
        var service = new ToolLevelService();
        service.SetOffset("white-charm", 1);
        service.SetOffset("hunter-conqueror", 1);

        service.ClearOffset("white-charm");

        Assert.Equal(0, service.GetOffset("white-charm"));
        Assert.Equal(1, service.GetOffset("hunter-conqueror"));
        Assert.Equal(1, service.TemporaryOffset);
    }

    [Fact]
    public void EffectiveLevel_ClampsWithMultipleOffsets()
    {
        var service = new ToolLevelService();
        service.SetLevel("Longneedle", 2);
        service.SetOffset("white-charm", 3);
        service.SetOffset("hunter-conqueror", 2);

        Assert.Equal(3, service.EffectiveLevel("Longneedle"));
    }

    [Fact]
    public void SetOffsetForTool_AffectsOnlyThatTool()
    {
        var service = new ToolLevelService();
        service.SetLevel("Longneedle", 2);
        service.SetLevel("Compass", 2);

        service.SetOffsetForTool("white-charm-kingsoul", "Longneedle", 1);

        Assert.Equal(3, service.EffectiveLevel("Longneedle"));
        Assert.Equal(2, service.EffectiveLevel("Compass"));
    }

    [Fact]
    public void ClearToolOffsets_RemovesSource()
    {
        var service = new ToolLevelService();
        service.SetLevel("Longneedle", 2);
        service.SetOffsetForTool("white-charm-kingsoul", "Longneedle", 1);
        service.SetOffsetForTool("white-charm-kingsoul", "Compass", 1);

        service.ClearToolOffsets("white-charm-kingsoul");

        Assert.Equal(2, service.EffectiveLevel("Longneedle"));
        Assert.Equal(1, service.EffectiveLevel("Compass"));
    }

    [Fact]
    public void OffsetChanges_RaiseChanged()
    {
        var service = new ToolLevelService();
        var changes = 0;
        service.Changed += () => changes++;

        service.SetOffset("white-charm", 1);
        service.SetOffset("white-charm", 1);
        service.ClearOffset("white-charm");
        service.SetOffsetForTool("hunter-conqueror", "Longneedle", 1);
        service.ClearOffsetForTool("hunter-conqueror", "Longneedle");
        service.ClearOffsetForTool("hunter-conqueror", "Longneedle");

        Assert.Equal(4, changes);
    }

    [Fact]
    public void ResetLevels_RestoresBaseOne()
    {
        var service = new ToolLevelService();
        service.SetLevel("Longneedle", 3);
        service.SetLevel("Compass", 2);

        var count = service.ResetLevels();

        Assert.Equal(2, count);
        Assert.Equal(1, service.GetLevel("Longneedle"));
        Assert.Equal(1, service.GetLevel("Compass"));
    }
}
