namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Compass（黄）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class CompassTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Compass",
        IsBlue: false,
        Level1Effect: "地图界面显示Hornet当前位置标记",
        Level2Effect: "暴击伤害从*3变为*4",
        Level3Effect: "暴击伤害从*3变为*5",
        Level2Effects: new ToolEffectSpec(CritMultiplierBonus: 1.0),
        Level3Effects: new ToolEffectSpec(CritMultiplierBonus: 2.0),
        WhiteSlotEffects: new ToolEffectSpec(CrossColorSlots: true));
}
