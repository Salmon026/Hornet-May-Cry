using CrestsEvolve.Core.State;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 测试模式：漫游者连击满（6/6）时，普攻 X 轴缩放 ×RangeMultiplier（距离 ×2）。
/// 仅作用于 NailAttackBase.OnSlashStarting 及调用 base 的子类普攻。
/// </summary>
public static class NailAttackRangePatch
{
    public static bool Enabled { get; set; } = true;
    public static float RangeMultiplier { get; set; } = 2f;

    public static void Postfix(NailAttackBase __instance)
    {
        if (!Enabled || RangeMultiplier <= 0f) return;
        if (!WandererPassiveBridge.IsActive()) return;
        if (WandererEnhancementState.Current?.IsEnhanced != true) return;

        var scale = __instance.transform.localScale;
        __instance.transform.localScale = new Vector3(scale.x * RangeMultiplier, scale.y, scale.z);
    }
}
