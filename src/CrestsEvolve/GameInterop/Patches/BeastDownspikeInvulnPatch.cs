using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 野兽强化期间下劈突进阶段附带无敌帧：
/// 游戏原生用 `cState.downspikeInvulnerabilitySteps > 0` 免疫敌人伤害（E1 反编译），
/// 在 Downspike.StartSlash（下劈起点）时补足步数。
/// </summary>
public static class BeastDownspikeInvulnPatch
{
    public const int InvulnerabilitySteps = 15; // 约 0.25s（60fps FixedUpdate）

    public static void Postfix(Downspike __instance)
    {
        if (!BeastPassiveBridge.IsEnhancementActive()) return;
        var hero = HeroController.instance;
        if (hero == null || hero.cState == null) return;
        hero.cState.downspikeInvulnerabilitySteps = Math.Max(
            hero.cState.downspikeInvulnerabilitySteps,
            InvulnerabilitySteps);
    }
}
