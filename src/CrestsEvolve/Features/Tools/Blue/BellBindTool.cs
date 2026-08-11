namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Bell Bind（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class BellBindTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Bell Bind",
        IsBlue: true,
        Level1Effect: "治疗期间受击免疫该次伤害，并造成范围伤害；击退与治疗取消仍生效",
        Level2Effect: "伤害*2",
        Level3Effect: "伤害*3",
        Level2Effects: new ToolEffectSpec(DamageMultiplier: 2.0),
        Level3Effects: new ToolEffectSpec(DamageMultiplier: 3.0),
        WhiteSlotEffects: new ToolEffectSpec(HealUninterruptible: true));
}
