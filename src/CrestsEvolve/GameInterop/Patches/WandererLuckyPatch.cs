using GlobalSettings;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// WAN-002: while the Wanderer passive is active and layer count > 0, keep the vanilla
/// "lucky" crit-buff state (harp HUD + random crit eligibility) even when silk < 9.
/// Respects the vanilla false branches (maggoted / crest not equipped).
/// </summary>
public static class WandererLuckyPatch
{
    public static void Postfix(HeroController __instance, ref bool __result)
    {
        if (__result) return;
        if (!WandererPassiveBridge.IsActive()) return;
        if (WandererPassiveBridge.LayerCount() <= 0) return;
        if (__instance.cState.isMaggoted) return;
        if (!Gameplay.WandererCrest.IsEquipped) return;
        __result = true;
    }
}
