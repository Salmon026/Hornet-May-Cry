using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 野兽掠食者：满层后蓄力斩冲刺阶段附加约 0.35s 无敌租约。
/// 以对象名含 "Charge Slash" 识别蓄力斩（U 近似），后续拿到帧级成员后再升级。
/// </summary>
public static class BeastPredatorChargeSlashInvulnPatch
{
    public static void Postfix(NailAttackBase __instance)
    {
        if (!BeastPassiveBridge.IsPredatorCharged()) return;
        var transform = __instance.transform;
        if (transform == null) return;
        if (transform.name.IndexOf("Charge Slash", StringComparison.OrdinalIgnoreCase) < 0) return;

        BeastPassiveBridge.AcquireChargeSlashInvulnerability?.Invoke();
    }
}
