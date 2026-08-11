namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Brolly Spike（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class BrollySpikeTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Brolly Spike",
        IsBlue: true,
        Level1Effect: "激活落披风/流浪者披风时绕身旋转斩击，伤害8+1/13+1/18+1/22+1/27+1（随制作包/针刺等级）",
        Level2Effect: "伤害*2",
        Level3Effect: "伤害*3",
        Level2Effects: new ToolEffectSpec(DamageMultiplier: 2.0),
        Level3Effects: new ToolEffectSpec(DamageMultiplier: 3.0),
        WhiteSlotEffects: new ToolEffectSpec(BrollyWhiteSilk: true));
}
