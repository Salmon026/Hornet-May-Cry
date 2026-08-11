namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Weighted Anklet（黄）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class WeightedAnkletTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Weighted Anklet",
        IsBlue: false,
        Level1Effect: "受击/针刺命中后退距离减半；受伤无敌+30%；最大下落速度+26%",
        Level2Effect: "后退距离减75%；受伤无敌+60%；最大下落速度+52%",
        Level3Effect: "后退距离为0；受伤无敌+90%；最大下落速度+78%",
        Level2Effects: new ToolEffectSpec(
            FallSpeedBonusPercent: 0.52,
            KnockbackMultiplier: 0.25,
            InvulnMultiplier: 1.6),
        Level3Effects: new ToolEffectSpec(
            FallSpeedBonusPercent: 0.78,
            KnockbackMultiplier: 0.0,
            InvulnMultiplier: 1.9),
        WhiteSlotEffects: new ToolEffectSpec(TwoDamageToOne: true));
}
