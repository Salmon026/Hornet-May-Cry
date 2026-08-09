using HarmonyLib;

namespace CrestsEvolve.Patches;

/// <summary>
/// 快捷切换的薄补丁层：只转发给门面实例，不承载任何玩法逻辑。
/// </summary>
[HarmonyPatch(typeof(HeroController), "Awake")]
internal static class CrestQuickSwitchHeroAwakePatch
{
    [HarmonyPostfix]
    private static void Postfix(HeroController __instance) =>
        Features.CrestSwitching.CrestQuickSwitchIntegration.Instance?.AttachHero(__instance);
}

[HarmonyPatch(typeof(HeroController), "Update")]
internal static class CrestQuickSwitchHeroUpdatePatch
{
    [HarmonyPostfix]
    private static void Postfix(HeroController __instance) =>
        Features.CrestSwitching.CrestQuickSwitchIntegration.Instance?.OnHeroUpdate(__instance);
}

[HarmonyPatch(typeof(ToolItemManager), "TryReplenishTools")]
internal static class CrestQuickSwitchBenchReplenishPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        ref bool doReplenish,
        ToolItemManager.ReplenishMethod method)
    {
        return Features.CrestSwitching.CrestQuickSwitchIntegration.Instance?
            .TryReplenishAllCrestsAtBench(ref doReplenish, method) ?? true;
    }
}
