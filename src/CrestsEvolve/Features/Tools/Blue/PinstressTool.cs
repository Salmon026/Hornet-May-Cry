namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Pinstress Tool（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class PinstressTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Pinstress Tool",
        IsBlue: true,
        Level1Effect: "蓄力斩（Needle Strike）蓄力时间-40%",
        Level2Effect: "蓄力时间-60%",
        Level3Effect: "蓄力时间-80%",
        Level2Effects: new ToolEffectSpec(NailChargeTimeFactor: 0.4),
        Level3Effects: new ToolEffectSpec(NailChargeTimeFactor: 0.2),
        WhiteSlotEffects: new ToolEffectSpec(ChargeSilkMultiplier: 3.0));
}
