using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 野兽普通亡怒（复用原版狂暴）的静态桥：
/// 锁血、激活狂暴由 BeastRageDriver 通过本桥驱动 GameInterop 访问器。
/// </summary>
public static class BeastRageBridge
{
    public static Func<bool> IsHealBlocked { get; set; } = () => false;

    public static Action<bool> SetHealBlocked { get; set; } = _ => { };

    public static Action SetRageActive { get; set; } = () => { };
}
