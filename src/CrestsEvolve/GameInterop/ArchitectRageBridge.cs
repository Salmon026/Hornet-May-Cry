using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 建筑师普通亡怒（ARC-020 本阶段口径）静态桥：所有工具伤害 ×1.75。
/// </summary>
public static class ArchitectRageBridge
{
    public static Func<bool> IsActive { get; set; } = () => false;

    public static Func<double> ToolDamageMultiplier { get; set; } = () => 1.75;

    /// <summary>建筑师亡怒plus（超级亡怒）激活。</summary>
    public static Func<bool> IsSuperRageActive { get; set; } = () => false;

    /// <summary>超级亡怒工具命中回丝数（ARC-022，xlsx）。</summary>
    public static Func<int> ToolSilkPerHit { get; set; } = () => 0;
}
