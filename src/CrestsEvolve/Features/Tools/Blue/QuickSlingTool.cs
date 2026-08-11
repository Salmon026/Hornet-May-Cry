namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Quick Sling（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class QuickSlingTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Quick Sling",
        IsBlue: true,
        Level1Effect: "一次投掷2个红工具，同时消耗2弹药；不影响燧石板、跳蚤酿造、等离子药瓶",
        Level2Effect: "一次投掷3个红工具",
        Level3Effect: "一次投掷4个红工具",
        Level2Effects: new ToolEffectSpec(
            QuickSlingThrowCount: 3,
            QuickSlingDurationMultiplier: 3,
            QuickSlingSyringeBlueHealth: 3),
        Level3Effects: new ToolEffectSpec(
            QuickSlingThrowCount: 4,
            QuickSlingDurationMultiplier: 4,
            QuickSlingSyringeBlueHealth: 4),
        WhiteSlotEffects: new ToolEffectSpec(
            QuickSlingWhiteSlotModifier: true,
            QuickSlingDurationMultiplier: 2,
            QuickSlingSyringeBlueHealth: 2));
}
