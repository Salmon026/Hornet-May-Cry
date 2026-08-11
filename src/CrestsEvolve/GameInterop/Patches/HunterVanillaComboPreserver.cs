using System;
using HarmonyLib;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 原版连击表唯一清零点保护：`HeroController.ResetHunterUpgCrestState()`
/// 是受击/换纹章清空的共同入口；被动层数 > 0 时跳过该清空，层数归 0 后放行。
/// </summary>
public static class HunterVanillaComboPreserver
{
    public static Func<int>? LayerCount { get; set; }

    public static bool Prefix()
    {
        // 层数 > 0：跳过原版清空；层数归 0：放行，原版自行处理。
        return (LayerCount?.Invoke() ?? 0) <= 0;
    }
}
