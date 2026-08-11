namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Zap Imbuement（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class ZapImbuementTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Zap Imbuement",
        IsBlue: true,
        Level1Effect: "丝技能伤害+25%（仅主伤害倍率），并按技能附加电击tick",
        Level2Effect: "丝技能伤害+50%（仅主伤害倍率）",
        Level3Effect: "丝技能伤害+75%（仅主伤害倍率）",
        Level2Effects: new ToolEffectSpec(SilkSkillDamageBonus: 0.25),
        Level3Effects: new ToolEffectSpec(SilkSkillDamageBonus: 0.50),
        WhiteSlotEffects: new ToolEffectSpec(SilkSkillDamageWhiteBonus: true));
}
