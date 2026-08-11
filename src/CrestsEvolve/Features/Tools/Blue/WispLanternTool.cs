namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Wisp Lantern（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class WispLanternTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Wisp Lantern",
        IsBlue: true,
        Level1Effect: "附近有敌人时每4秒消耗1缕丝线召唤一个Wisp自动攻击",
        Level2Effect: "每2秒召唤一个",
        Level3Effect: "每1秒召唤一个",
        Level2Effects: new ToolEffectSpec(WispSpawnIntervalSeconds: 2f),
        Level3Effects: new ToolEffectSpec(WispSpawnIntervalSeconds: 1f),
        WhiteSlotEffects: new ToolEffectSpec(WispNoSilkCost: true));
}
