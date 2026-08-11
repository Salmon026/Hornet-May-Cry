using CrestsEvolve.Core.State;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 女巫不灭之握：满层后攻速 ×1.3（攻击周期时间 ÷1.3）。
/// </summary>
public static class WitchGraspAttackSpeedPatch
{
    public static void Postfix(ref float __result)
    {
        if (!WitchPassiveBridge.IsGraspCharged()) return;
        __result = (float)(__result * AttackCycleSpeed.TimeFactor(1, 0.3));
    }
}
