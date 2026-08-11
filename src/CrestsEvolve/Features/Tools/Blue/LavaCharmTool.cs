namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Lava Charm（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class LavaCharmTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Lava Charm",
        IsBlue: true,
        Level1Effect: "火焰/岩浆类伤害减半；热地板/热墙安全时间额外+2秒；触发保护后5秒冷却",
        Level2Effect: "热地板/热墙安全时间在原本约0.7秒基础上额外+7秒；触发保护后进入1秒冷却",
        Level3Effect: "火焰/岩浆类伤害为0；热地板/热墙上不会受到伤害",
        Level2Effects: new ToolEffectSpec(LavaCooldownSeconds: 1),
        Level3Effects: new ToolEffectSpec(LavaDamageImmune: true),
        WhiteSlotEffects: new ToolEffectSpec(ColdDebuffImmune: true));
}
