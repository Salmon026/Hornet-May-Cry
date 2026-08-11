namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Reserve Bind（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2 = 可恢复 1 次免费缚丝；等级 3 = 可恢复 2 次免费缚丝；
/// 白槽：击败敌人 +1 层（不超过当前上限）。
/// </summary>
public static class ReserveBindTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Reserve Bind",
        IsBlue: true,
        Level1Effect: "免费治疗一次：消耗储备而不消耗丝线轴上的丝线；用完后须坐椅子恢复",
        Level2Effect: "免费治疗2次",
        Level3Effect: "免费治疗3次",
        Level2Effects: new ToolEffectSpec(ReserveFreeBindCharges: 2),
        Level3Effects: new ToolEffectSpec(ReserveFreeBindCharges: 3),
        WhiteSlotEffects: new ToolEffectSpec(ReserveWhiteKillRepair: true));
}
