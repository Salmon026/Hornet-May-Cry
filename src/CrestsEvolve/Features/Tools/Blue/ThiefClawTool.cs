namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Thief Claw（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class ThiefClawTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Thief Claw",
        IsBlue: true,
        Level1Effect: "丝线爪击（Clawline）增加第三段攻击：伤害=基础针刺伤害的0.25倍，同时偷取敌人念珠与碎片",
        Level2Effect: "伤害=基础针刺伤害的0.5倍",
        Level3Effect: "伤害=基础针刺伤害",
        Level2Effects: new ToolEffectSpec(ClawlineDamageMultiplier: 2.0),
        Level3Effects: new ToolEffectSpec(ClawlineDamageMultiplier: 4.0),
        WhiteSlotEffects: new ToolEffectSpec(ClawlineNoSilkCost: true));
}
