namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// REA-025（缚丝充能部分）：收割者亡怒plus期间，缚丝完成后充能下一次攻击必定暴击。
/// 复用原版 QueuedNextHitCritical（DamageEnemies.DoDamage 消费并清除，幂等不可叠加）。
/// </summary>
public static class ReaperSuperRageBindCritPatch
{
    public static void Postfix(HeroController __instance)
    {
        if (!ReaperSuperRageBridge.IsActive()) return;
        if (__instance == null) return;

        var state = __instance.WandererState;
        if (state.QueuedNextHitCritical) return;
        state.QueuedNextHitCritical = true;
        __instance.WandererState = state;
    }
}
