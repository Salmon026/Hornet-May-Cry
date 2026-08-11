using System;

namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// 记忆晶石等级 2/3 补足冰像的纯规则。
/// 原版受击已生成 1 个冰像；等级 2/3 时额外生成 count-1 个，使总数达到 2/3。
/// 白槽优先：占白槽时不走受击补足（白槽效果=回血触发）。
/// </summary>
public static class RevengeCrystalRules
{
    public static bool ShouldSpawnExtras(
        bool equipped,
        bool inWhiteSlot,
        int effectiveLevel,
        int configuredCount) =>
        equipped && effectiveLevel >= 2 && configuredCount >= 2;

    public static int ExtraCount(int configuredCount) => Math.Max(0, configuredCount - 1);
}
