using CrestsEvolve.Core.State;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// WAN-001 attack speed: divides attack-cycle timings by (1 + perLayer * layers)
/// while the Wanderer passive is active. Patched onto HeroControllerConfig time getters
/// and HeroController.CurrentNailChargeTime; QuickAttackSpeedMult is intentionally left
/// untouched so the quickening math does not cancel the bonus.
/// </summary>
public static class WandererAttackSpeedPatch
{
    public static double PerLayer { get; set; } = AttackCycleSpeed.DefaultPerLayer;

    public static void Postfix(ref float __result)
    {
        if (!WandererPassiveBridge.IsActive()) return;
        var layers = WandererPassiveBridge.LayerCount();
        if (layers <= 0) return;
        __result = (float)(__result * AttackCycleSpeed.TimeFactor(layers, PerLayer));
    }
}
