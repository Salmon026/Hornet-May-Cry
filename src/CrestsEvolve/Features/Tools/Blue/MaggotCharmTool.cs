namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Maggot Charm（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class MaggotCharmTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Maggot Charm",
        IsBlue: true,
        Level1Effect: "免疫3次泥虫感染（HUD花环递减）；坐椅子或获得新面具后完全修复",
        Level2Effect: "花环在治疗后修复",
        Level3Effect: "花环不会损坏",
        Level2Effects: new ToolEffectSpec(MaggotRepairOnHeal: true),
        Level3Effects: new ToolEffectSpec(MaggotImmune: true),
        WhiteSlotEffects: new ToolEffectSpec(MaggotRepairOnKill: true));
}
