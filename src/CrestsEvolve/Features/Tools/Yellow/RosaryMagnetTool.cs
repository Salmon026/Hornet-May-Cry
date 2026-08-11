namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Rosary Magnet（黄）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class RosaryMagnetTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Rosary Magnet",
        IsBlue: false,
        Level1Effect: "将敌人掉落或念珠宝箱散落的念珠吸向Hornet",
        Level2Effect: "每个获取的念珠价值*2",
        Level3Effect: "每个获取的念珠价值*4",
        Level2Effects: new ToolEffectSpec(GeoValueMultiplier: 2.0),
        Level3Effects: new ToolEffectSpec(GeoValueMultiplier: 4.0),
        WhiteSlotEffects: new ToolEffectSpec(RosaryMagnetWhiteShards: true));
}
