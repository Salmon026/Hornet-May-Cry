namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 黄/蓝工具定义：等级与功能对应表。
/// 等级 1 = 原版效果（本 Mod 默认不修饰，Level1Effect 只作登记）；
/// 等级 2/3 = 待实现效果，后续在此登记描述并挂接具体功能。
/// </summary>
public sealed record ToolDefinition(
    string Name,
    bool IsBlue,
    string? Level2Effect = null,
    string? Level3Effect = null,
    string? Level1Effect = null,
    ToolEffectSpec? Level2Effects = null,
    ToolEffectSpec? Level3Effects = null,
    ToolEffectSpec? WhiteSlotEffects = null)
{
    /// <summary>
    /// 按等级与白槽条件解析最终效果；白槽特殊功能与等级效果叠加。
    /// </summary>
    public ToolEffectSpec ResolveEffects(int level, bool inWhiteSlot)
    {
        var baseSpec = level switch
        {
            2 => Level2Effects,
            3 => Level3Effects,
            _ => null,
        } ?? ToolEffectSpec.None;
        return inWhiteSlot && WhiteSlotEffects != null
            ? ToolEffectSpec.Merge(baseSpec, WhiteSlotEffects)
            : baseSpec;
    }
}
