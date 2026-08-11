namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Poison Pouch（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class PoisonPouchTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Poison Pouch",
        IsBlue: true,
        Level1Effect: "大部分红工具命中附加中毒：持续2跳，每跳伤害随制作包为1/2/2/3/3；重复命中刷新中毒时间",
        Level2Effect: "伤害*2",
        Level3Effect: "伤害*3",
        Level2Effects: new ToolEffectSpec(DamageMultiplier: 2.0),
        Level3Effects: new ToolEffectSpec(DamageMultiplier: 3.0),
        WhiteSlotEffects: new ToolEffectSpec(PoisonStacking: true));
}
