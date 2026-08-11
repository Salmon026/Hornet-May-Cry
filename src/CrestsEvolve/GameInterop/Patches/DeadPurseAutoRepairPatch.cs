using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// Dead Mans Purse white-slot effect: consumed tools are automatically repaired to full.
/// Hooks ToolItem.SavedData setter (shared exit for consume/replenish paths) and detects
/// AmountLeft dropping from &gt;0 to 0, then calls CollectFree(storage amount) for free.
/// Reserve Bind is skipped because its free-bind restore is owned by ReserveBindFreeBindPatch.
/// </summary>
public static class DeadPurseAutoRepairPatch
{
    public static Func<string, bool>? IsEquippedInWhiteSlot;

    public static void Prefix(ToolItem __instance, ref ToolItemsData.Data __state)
    {
        __state = __instance.SavedData;
    }

    public static void Postfix(ToolItem __instance, ToolItemsData.Data value, ToolItemsData.Data __state)
    {
        if (__state.AmountLeft <= 0) return; // already empty before this write
        if (value.AmountLeft != 0) return; // this write is not a consume-to-zero
        if (string.Equals(__instance.name, "Reserve Bind", StringComparison.Ordinal)) return;
        if (IsEquippedInWhiteSlot?.Invoke("Dead Mans Purse") != true) return;
        if (!__instance.IsAutoReplenished()) return;
        __instance.CollectFree(ToolItemManager.GetToolStorageAmount(__instance));
    }
}
