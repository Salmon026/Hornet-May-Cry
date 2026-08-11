namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Bone Necklace（黄）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class BoneNecklaceTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Bone Necklace",
        IsBlue: false,
        Level1Effect: "敌人掉落的碎片数量+25%（向上取整）",
        Level2Effect: "每个获取的碎片价值*2",
        Level3Effect: "每个获取的碎片价值*4",
        Level2Effects: new ToolEffectSpec(ShardValueMultiplier: 2.0),
        Level3Effects: new ToolEffectSpec(ShardValueMultiplier: 4.0),
        WhiteSlotEffects: new ToolEffectSpec(ShardInstantPickup: true));
}
