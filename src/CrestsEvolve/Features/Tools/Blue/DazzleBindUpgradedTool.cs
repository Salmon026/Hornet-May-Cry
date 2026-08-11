namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Dazzle Bind Upgraded（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class DazzleBindUpgradedTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Dazzle Bind Upgraded",
        IsBlue: true,
        Level1Effect: "治疗（Bind）后造成15/24/33/42/51 + 2次×8范围伤害（双生爪镜）",
        Level2Effect: "伤害*2",
        Level3Effect: "伤害*3",
        Level2Effects: new ToolEffectSpec(DamageMultiplier: 2.0),
        Level3Effects: new ToolEffectSpec(DamageMultiplier: 3.0),
        WhiteSlotEffects: new ToolEffectSpec(DazzleWhiteOnHit: true));
}
