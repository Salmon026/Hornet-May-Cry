namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// White Ring（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class WhiteRingTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "White Ring",
        IsBlue: true,
        Level1Effect: "丝线被动再生速度+35%；可再生的丝线上限+1缕",
        Level2Effect: "丝线被动再生速度+70%；可再生的丝线上限+2缕",
        Level3Effect: "丝线被动再生速度+105%；可再生的丝线上限+3缕",
        Level2Effects: new ToolEffectSpec(SilkRegenCapBonus: 2, SilkRegenSpeedFactor: 1.70),
        Level3Effects: new ToolEffectSpec(SilkRegenCapBonus: 3, SilkRegenSpeedFactor: 2.05),
        WhiteSlotEffects: new ToolEffectSpec(SilkRegenNoResetOnChange: true));
}
