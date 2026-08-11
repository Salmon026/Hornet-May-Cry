namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Dead Mans Purse (yellow) level definitions, from xlsx row 30.
/// Level 1 = vanilla; levels 2/3 and white slot are wired in BlueToolEffectPatches.
/// </summary>
public static class DeadMansPurseTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Dead Mans Purse",
        IsBlue: false,
        Level1Effect: "死亡时保留一半念珠（四舍五入到整数），其余留在茧中；并允许念珠炮（Rosary Cannon）在死亡之间重新装填。",
        Level2Effect: "死亡时保留75%念珠（四舍五入到整数）。",
        Level3Effect: "死亡时保留99%念珠（四舍五入到整数，最少给茧内留下1颗）。",
        Level2Effects: new ToolEffectSpec(DeadPurseHoldPercent: 0.75),
        Level3Effects: new ToolEffectSpec(
            DeadPurseHoldPercent: 0.99,
            DeadPurseMinOneCocoon: true),
        WhiteSlotEffects: new ToolEffectSpec(DeadPurseWhiteAutoRepair: true));
}
