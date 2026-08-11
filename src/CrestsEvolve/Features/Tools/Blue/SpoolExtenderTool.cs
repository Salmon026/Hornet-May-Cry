namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Spool Extender（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class SpoolExtenderTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Spool Extender",
        IsBlue: true,
        Level1Effect: "丝线轴上限+3缕（即使尚未拾取茧也生效）",
        Level2Effect: "丝线轴上限+6缕",
        Level3Effect: "丝线轴上限+9缕",
        Level2Effects: new ToolEffectSpec(SilkCapBonus: 6),
        Level3Effects: new ToolEffectSpec(SilkCapBonus: 9),
        WhiteSlotEffects: new ToolEffectSpec(SilkCapWhiteDouble: true));
}
