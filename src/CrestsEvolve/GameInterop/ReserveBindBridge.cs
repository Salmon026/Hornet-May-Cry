using System;

namespace CrestsEvolve.GameInterop;

/// <summary>储备缚丝补丁与驱动之间的静态桥。</summary>
public static class ReserveBindBridge
{
    public static Func<bool> IsEquipped { get; set; } = () => false;
    public static Func<bool> TryRestore { get; set; } = () => false;

    /// <summary>白槽击杀后真正修复原版储备工具（AmountLeft=0 时 CollectFree(1)）。</summary>
    public static Func<bool>? TryRepairTool { get; set; }
}
