using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// ARC-020（本阶段口径）：建筑师普通亡怒期间所有工具伤害 ×1.75。
/// 仅玩家伤害且 HitInstance.RepresentingTool 非空（E1 工具伤害识别字段）；普攻不加成。
/// </summary>
public static class ArchitectRageDamagePatch
{
    public static void Prefix(ref HitInstance hitInstance)
    {
        if (!ArchitectRageBridge.IsActive()) return;
        if (!hitInstance.IsHeroDamage || hitInstance.RepresentingTool == null) return;

        var multiplier = ArchitectRageBridge.ToolDamageMultiplier();
        if (multiplier <= 1.0) return;
        hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * multiplier);
    }
}
