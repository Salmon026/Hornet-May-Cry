namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Revenge Crystal（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class RevengeCrystalTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Revenge Crystal",
        IsBlue: true,
        Level1Effect: "受击后延迟生成冰像，敌人接触或被Hornet攻击命中时爆炸（伤害10/16/22/28/34）",
        Level2Effect: "生成2冰像",
        Level3Effect: "生成3冰像",
        Level2Effects: new ToolEffectSpec(RevengeCrystalCount: 2),
        Level3Effects: new ToolEffectSpec(RevengeCrystalCount: 3),
        WhiteSlotEffects: new ToolEffectSpec(RevengeWhiteOnHeal: true));
}
