namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Wallcling (yellow) level definitions, from xlsx row 34.
/// Level 1 = vanilla; levels 2/3 are wired in BlueToolEffectPatches.
/// White slot (45-degree needle while clinging) is registered but not wired (no static hook found).
/// </summary>
public static class WallclingTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Wallcling",
        IsBlue: false,
        Level1Effect: "攀墙（Cling Grip）时不再下滑，可固定在墙上；松开移动输入即取消。/ 高处坠落贴墙会先滑一小段再停住。",
        Level2Effect: "上墙的一瞬间获得0.2s无敌。",
        Level3Effect: "上墙的一瞬间获得0.5s无敌。",
        Level2Effects: new ToolEffectSpec(WallclingInvulnSeconds: 0.2f),
        Level3Effects: new ToolEffectSpec(WallclingInvulnSeconds: 0.5f),
        WhiteSlotEffects: new ToolEffectSpec(WallclingWhiteAngleThrow: true));
}
