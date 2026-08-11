using GlobalSettings;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// ARC-022（xlsx 口径）：建筑师亡怒plus——所有工具命中像平 A 一样恢复丝线。
/// 挂在 HealthManager.Hit Postfix，仅玩家伤害且 RepresentingTool 非空（E1 工具伤害识别字段）。
/// </summary>
public static class ArchitectSuperRageToolSilkPatch
{
    public static void Postfix(HitInstance hitInstance)
    {
        if (!ArchitectRageBridge.IsSuperRageActive() || !IsToolHit(hitInstance)) return;

        var silk = ArchitectRageBridge.ToolSilkPerHit();
        if (silk <= 0) return;

        var hero = HeroController.instance;
        if (hero != null)
        {
            hero.AddSilk(silk, false, SilkSpool.SilkAddSource.Normal);
        }
    }

    /// <summary>工具命中判定：玩家伤害且 RepresentingTool 非空（E1）。</summary>
    public static bool IsToolHit(HitInstance hit) =>
        hit.IsHeroDamage && hit.RepresentingTool != null;
}
