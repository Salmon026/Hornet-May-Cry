using System.Linq;
using CrestsEvolve.Features.StatusIcons;
using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

/// <summary>
/// 蓝/黄工具“每工具一文件 + 等级 1/2/3 对应表”的契约测试。
/// </summary>
public sealed class ToolDefinitionTests
{
    [Fact]
    public void BlueTools_HasAllLevelSlots()
    {
        Assert.Equal(23, BlueTools.All.Count);
        foreach (var tool in BlueTools.All)
        {
            Assert.True(tool.IsBlue);
            Assert.False(string.IsNullOrWhiteSpace(tool.Level1Effect));
            Assert.False(string.IsNullOrWhiteSpace(tool.Level2Effect));
            Assert.False(string.IsNullOrWhiteSpace(tool.Level3Effect));
        }
    }

    [Fact]
    public void YellowTools_HasAllLevelSlots()
    {
        Assert.Equal(13, YellowTools.All.Count);
        foreach (var tool in YellowTools.All)
        {
            Assert.False(tool.IsBlue);
            Assert.False(string.IsNullOrWhiteSpace(tool.Level1Effect));
            Assert.False(string.IsNullOrWhiteSpace(tool.Level2Effect));
            Assert.False(string.IsNullOrWhiteSpace(tool.Level3Effect));
        }
    }

    [Fact]
    public void ToolNames_AreUniqueAcrossCatalog()
    {
        var names = ToolCatalog.All.Select(t => t.Name).ToArray();
        Assert.Equal(names.Length, names.Distinct().Count());
    }

    [Fact]
    public void ToolCatalog_IncludesBlueYellowAndWhite()
    {
        Assert.Equal(23 + 13 + WhiteTools.All.Count, ToolCatalog.All.Count);
    }

    [Fact]
    public void BlueAndYellowTools_AllHaveThreeLevelHudMax()
    {
        var defaults = StatusIconDefaults.CreateEntryDefaults();
        foreach (var tool in BlueTools.All.Concat(YellowTools.All))
        {
            if (tool.Name == DiceToolState.ToolName) continue; // 骰子由 DiceToolState 管理，上限动态 8/12
            var key = StatusIconDefaults.ToolKey(tool.Name);
            Assert.True(defaults.TryGetValue(key, out var entry), $"Missing HUD entry: {tool.Name}");
            Assert.Equal(3, entry!.Max);
        }
    }
}
