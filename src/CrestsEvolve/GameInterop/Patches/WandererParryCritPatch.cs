namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// WAN-004: after a nail parry, the first following hit is guaranteed critical.
/// The game's own DamageEnemies.DoDamage consumes QueuedNextHitCritical and clears it,
/// and the boolean is idempotent so consecutive parries cannot stack.
/// </summary>
public static class WandererParryCritPatch
{
    public static void Postfix(HeroController __instance)
    {
        if (!WandererPassiveBridge.IsActive()) return;
        var state = __instance.WandererState;
        if (state.QueuedNextHitCritical) return;
        state.QueuedNextHitCritical = true;
        __instance.WandererState = state;
    }
}
