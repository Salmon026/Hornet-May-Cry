namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Shell Satchel (yellow) level definitions, from xlsx row 31.
/// Level 1 = vanilla; levels 2/3 and white slot are wired in BlueToolEffectPatches.
/// </summary>
public static class ShellSatchelTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Shell Satchel",
        IsBlue: false,
        Level1Effect: "Steel Soul 模式专属（替换亡虫囊）：红工具容量增加（数值随工具袋等级）；卸下壳囊或更换纹章后多余工具消失，重新装备需用碎片重新制作。",
        Level2Effect: "齿轮蜂数量上限变为8。",
        Level3Effect: "齿轮蜂数量上限变为12。",
        Level2Effects: new ToolEffectSpec(ShellSatchelCogworkFlierCap: 8),
        Level3Effects: new ToolEffectSpec(ShellSatchelCogworkFlierCap: 12),
        WhiteSlotEffects: new ToolEffectSpec(ShellSatchelWhiteFixedShardCost: true));
}
