using HarmonyLib;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 女巫吸血链：链激活时，任何 >=9 的耗丝降到 5（正常治疗/缚丝为 9，连续触发为 5）。
/// </summary>
public static class WitchTakeSilkCostPatch
{
    public const int ReducedCost = 5;

    private static bool _probeLogged;

    public static void Prefix(ref int amount, SilkSpool.SilkTakeSource source)
    {
        if (!WitchPassiveBridge.IsBindChainActive() || amount < 9) return;
        if (!_probeLogged)
        {
            _probeLogged = true;
            Debug.LogWarning(
                $"[WitchBind][probe] TakeSilk reduced 9 -> {ReducedCost} while bind chain active (source={source}).");
        }
        amount = ReducedCost;
    }
}
