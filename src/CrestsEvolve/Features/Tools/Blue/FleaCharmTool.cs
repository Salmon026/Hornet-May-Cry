namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Flea Charm（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class FleaCharmTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Flea Charm",
        IsBlue: true,
        Level1Effect: "满血时丝技能消耗由4缕降为3缕",
        Level2Effect: "降为2缕",
        Level3Effect: "降为1缕",
        Level2Effects: new ToolEffectSpec(SilkSkillCost: 2),
        Level3Effects: new ToolEffectSpec(SilkSkillCost: 1),
        WhiteSlotEffects: new ToolEffectSpec(SilkSkillCostNoHealthGate: true));
}
