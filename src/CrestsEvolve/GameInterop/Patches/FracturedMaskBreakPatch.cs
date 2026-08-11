using System;
using GlobalSettings;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 碎面甲破碎/修复：PlayerData.TakeHealth 是原版唯一把 AmountLeft 置 0 的入口（E1）。
/// 充能 >0 时 -1 并立即恢复 AmountLeft，充能 =0 保持破碎直到坐椅。
/// </summary>
public static class FracturedMaskBreakPatch
{
    public static void Prefix(PlayerData __instance, ref int __state)
    {
        __state = ReadAmountLeft();
    }

    public static void Postfix(PlayerData __instance, int __state)
    {
        if (__state <= 0) return; // 原本已破碎或读取失败
        if (ReadAmountLeft() != 0) return; // 本次没有破碎
        if (!FracturedMaskBridge.IsEquipped()) return;
        if (!FracturedMaskBridge.TryRepair()) return;

        var tool = Gameplay.FracturedMaskTool;
        if (tool == null) return;
        var data = tool.SavedData;
        data.AmountLeft = ToolItemManager.GetToolStorageAmount(tool);
        if (data.AmountLeft <= 0) data.AmountLeft = 1;
        tool.SavedData = data;
        EventRegister.SendEvent(EventRegisterEvents.HealthUpdate);
    }

    private static int ReadAmountLeft()
    {
        try
        {
            var tool = Gameplay.FracturedMaskTool;
            return tool != null ? tool.SavedData.AmountLeft : 0;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FracturedMask] AmountLeft read failed: {ex.Message}");
            return -1;
        }
    }
}
