namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Scuttlebrace (yellow) level definitions, from xlsx row 33.
/// Level 1 = vanilla; levels 2/3 and white slot are wired in BlueToolEffectPatches + ScuttleBindMovePatch.
/// </summary>
public static class ScuttlebraceTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Scuttlebrace",
        IsBlue: false,
        Level1Effect: "下+冲刺（DOWN+SPRINT）向后快速爬行撤退，可空中多次使用；Hitbox变矮变宽，部分攻击可从头顶飞过；敌人招架窗口内使用有特殊闪避动画。/ 爬行速度约步行+80%；搭配丝速脚环时爬行速度再+26%。",
        Level2Effect: "使用的一瞬间获得0.2s无敌。",
        Level3Effect: "使用的一瞬间获得0.5s无敌。",
        Level2Effects: new ToolEffectSpec(ScuttleInvulnSeconds: 0.2f),
        Level3Effects: new ToolEffectSpec(ScuttleInvulnSeconds: 0.5f),
        WhiteSlotEffects: new ToolEffectSpec(ScuttleWhiteMoveWhileBind: true));
}
