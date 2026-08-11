using System;

namespace CrestsEvolve.GameInterop;

/// <summary>碎面甲破碎补丁与驱动之间的静态桥。</summary>
public static class FracturedMaskBridge
{
    public static Func<bool> IsEquipped { get; set; } = () => false;
    public static Func<bool> TryRepair { get; set; } = () => false;
}
