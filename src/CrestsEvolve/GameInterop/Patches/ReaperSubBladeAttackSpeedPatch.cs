using CrestsEvolve.Core.State;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 收割者丛刃攻速：充能普攻次数 >0 时，攻击周期时间 ÷ (1 + bonus)（默认 +30%）。
/// 与漫步者/女巫攻速补丁共存，各自通过桥接判断。
/// </summary>
public static class ReaperSubBladeAttackSpeedPatch
{
    public static double Bonus { get; set; } = 0.30;

    public static void Postfix(ref float __result)
    {
        if (!ReaperPassiveBridge.IsSubBladeCharged()) return;
        __result = (float)(__result * AttackCycleSpeed.TimeFactor(1, Bonus));
    }
}
