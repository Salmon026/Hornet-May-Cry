namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Mosscreep Tool 1（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class MosscreepTool1
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Mosscreep Tool 1",
        IsBlue: true,
        Level1Effect: "每次受击在丝线轴生成1个绿色丝球，累计2次受击转化为1缕完整丝线",
        Level2Effect: "每次受击在丝线轴生成2个绿色丝球",
        Level3Effect: "每次受击在丝线轴生成4个绿色丝球",
        Level2Effects: new ToolEffectSpec(MossSpoolsPerHit: 2),
        Level3Effects: new ToolEffectSpec(MossSpoolsPerHit: 4),
        WhiteSlotEffects: new ToolEffectSpec(MossSilkPerWhiteHit: 1));
}
