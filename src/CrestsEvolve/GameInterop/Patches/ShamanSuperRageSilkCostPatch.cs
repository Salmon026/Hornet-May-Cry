using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// SHA-022：萨满亡怒plus——所有技能释放丝线消耗 -1，下限 0（用户确认可免费）。
/// 挂在 PlayerData.SilkSkillCost getter Postfix，与 Flea Charm 的 Postfix 共存。
/// </summary>
public static class ShamanSuperRageSilkCostPatch
{
    public static void Postfix(PlayerData __instance, ref int __result)
    {
        if (!ShamanRageBridge.IsSuperRageActive()) return;
        __result = ApplyCostReduction(__result);
    }

    /// <summary>减 1 格且不为负（下限 0）。</summary>
    public static int ApplyCostReduction(int cost) => Math.Max(0, cost - 1);
}
