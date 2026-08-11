using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 建筑师被动补丁与纯逻辑之间的静态桥。默认惰性值保证未接线时按原版运行。
/// </summary>
public static class ArchitectPassiveBridge
{
    /// <summary>工具修复（ARC-002）：建筑师纹章 + Ionia 门控开启时才生效。</summary>
    public static Func<bool> IsToolRepairActive { get; set; } = () => false;
}
