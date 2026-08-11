using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 女巫余震：层数 >0 时冲刺进入无敌（借 InvulnerabilityLeaseService，约 0.35s）。
/// </summary>
public static class WitchDashInvulnPatch
{
    public static void Postfix()
    {
        if (WitchPassiveBridge.AftershockLayers() <= 0) return;
        WitchPassiveBridge.AcquireDashInvulnerability?.Invoke();
    }
}
