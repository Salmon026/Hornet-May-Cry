using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 收割者从刃（REA-004~008）补丁与纯逻辑驱动之间的静态桥。
/// 默认惰性值保证未接线时所有补丁按原版行为运行。
/// </summary>
public static class ReaperFireBladeBridge
{
    public static Func<int> Layers { get; set; } = () => 0;

    public static Func<double> DamageMultiplier { get; set; } = () => 1.0;

    public static bool IsActive() => Layers() > 0;
}
