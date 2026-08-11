using System;

namespace CrestsEvolve.GameInterop;

/// <summary>亡者之怒工具门控与亡怒系统之间的静态桥。</summary>
public static class RageToolBridge
{
    public static Func<bool> IsActive { get; set; } = () => false;
}
