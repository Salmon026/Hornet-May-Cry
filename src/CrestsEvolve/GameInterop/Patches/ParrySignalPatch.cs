using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 拼刀信号（HeroController.NailParry Postfix）：从刃 3 层消耗燃爆的触发源之一。
/// 与 Wanderer 拼刀必暴补丁共存。
/// </summary>
public static class ParrySignalPatch
{
    public static Action? Parried;

    public static void Postfix() => Parried?.Invoke();
}
