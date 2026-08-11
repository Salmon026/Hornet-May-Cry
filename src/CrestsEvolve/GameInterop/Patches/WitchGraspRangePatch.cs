using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 女巫不灭之握：满层后普攻距离 ×1.3（X 轴缩放，与漫步者距离补丁同风格）。
/// </summary>
public static class WitchGraspRangePatch
{
    public const float RangeMultiplier = 1.3f;

    public static void Postfix(NailAttackBase __instance)
    {
        if (!WitchPassiveBridge.IsGraspCharged()) return;
        var scale = __instance.transform.localScale;
        __instance.transform.localScale = new Vector3(scale.x * RangeMultiplier, scale.y, scale.z);
    }
}
