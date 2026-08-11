using System;

namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 速射索白槽修饰的纯规则：
/// 速射索装在白槽时，燧石板 / 跳蚤酿造 / 等离子药瓶按重投系数 n 增强。
/// 燧石板与跳蚤酿造持续时间 ×n；等离子药瓶一次动作增加 n 格蓝血。
/// </summary>
public static class QuickSlingWhiteSlotRules
{
    public const int BaseThrowCount = 2;
    public const int DefaultSyringeBlueHealth = 2;

    public static bool IsWhiteSlotModifiedTool(string toolName) =>
        string.Equals(toolName, "Flintstone", StringComparison.Ordinal)
        || string.Equals(toolName, "Flea Brew", StringComparison.Ordinal)
        || string.Equals(toolName, "Lifeblood Syringe", StringComparison.Ordinal);

    public static bool ShouldApplyWhiteSlotModifier(
        ToolEffectSpec quickSlingEffects,
        bool quickSlingInWhiteSlot,
        string toolName) =>
        quickSlingEffects != null
        && quickSlingEffects.QuickSlingWhiteSlotModifier
        && quickSlingInWhiteSlot
        && IsWhiteSlotModifiedTool(toolName);

    /// <summary>重投系数 n：显式数据优先，否则按速射索总投掷数（L1 缺省为 2）。</summary>
    public static double DurationMultiplier(ToolEffectSpec quickSlingEffects)
    {
        if (quickSlingEffects == null) return 1.0;
        if (quickSlingEffects.QuickSlingDurationMultiplier > 0.0)
        {
            return quickSlingEffects.QuickSlingDurationMultiplier;
        }
        if (quickSlingEffects.QuickSlingThrowCount > 0)
        {
            return quickSlingEffects.QuickSlingThrowCount;
        }
        return BaseThrowCount;
    }

    /// <summary>生质液瓶一次动作增加 n 格蓝血，n 与重投系数一致。</summary>
    public static int SyringeBlueHealth(ToolEffectSpec quickSlingEffects) =>
        quickSlingEffects != null && quickSlingEffects.QuickSlingSyringeBlueHealth > 0
            ? quickSlingEffects.QuickSlingSyringeBlueHealth
            : (int)Math.Round(DurationMultiplier(quickSlingEffects ?? ToolEffectSpec.None));

    /// <summary>只有可抛掷的普通红工具才允许自定义连投；白槽修饰工具本身不走投掷链。</summary>
    public static bool ShouldStartThrowChain(bool isWhiteSlotModifiedTool, int throwCount) =>
        !isWhiteSlotModifiedTool && throwCount > BaseThrowCount;
}
