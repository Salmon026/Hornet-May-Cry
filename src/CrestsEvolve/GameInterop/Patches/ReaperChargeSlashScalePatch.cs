using System;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 收割者强化模式下蓄力攻击变大（参考 BetterReaper GREAT_SLASH_SCALE：
/// 原版 1.3 → 1.45，相对 29/26）。只在强化模式生效，退出后恢复原缩放。
/// </summary>
public static class ReaperChargeSlashScalePatch
{
    public static Func<bool> IsReaperModeActive { get; set; } = () => false;

    private const float VanillaScale = 1.3f;
    private const float EnhancedScale = 1.6f;
    private static readonly float RelativeMultiplier = EnhancedScale / VanillaScale;

    public static void Postfix(NailAttackBase __instance)
    {
        var transform = __instance.transform;
        if (transform == null) return;
        if (transform.name.IndexOf("Charge Slash", StringComparison.OrdinalIgnoreCase) < 0) return;

        var marker = transform.GetComponent<ChargeSlashScaleMarker>();
        if (marker == null)
        {
            marker = transform.gameObject.AddComponent<ChargeSlashScaleMarker>();
            marker.Original = transform.localScale;
        }

        transform.localScale = IsReaperModeActive()
            ? new Vector3(
                marker.Original.x * RelativeMultiplier,
                marker.Original.y * RelativeMultiplier,
                marker.Original.z)
            : marker.Original;
    }

    private sealed class ChargeSlashScaleMarker : MonoBehaviour
    {
        public Vector3 Original;
    }
}
