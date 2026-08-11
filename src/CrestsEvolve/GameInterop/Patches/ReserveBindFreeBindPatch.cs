using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 储备缚丝免费缚丝恢复：ToolItem.SavedData 是所有 ToolItem 消耗/补充路径的共同出口。
/// 检测 Reserve Bind 的 AmountLeft 从 >0 变为 0（免费缚丝被使用），
/// 若充能 >0 则 -1 并立即 CollectFree(1) 恢复；充能 =0 保持原版“需坐椅恢复”。
/// </summary>
public static class ReserveBindFreeBindPatch
{
    public static void Prefix(ToolItem __instance, ref ToolItemsData.Data __state)
    {
        __state = __instance.SavedData;
    }

    public static void Postfix(ToolItem __instance, ToolItemsData.Data value, ToolItemsData.Data __state)
    {
        if (__state.AmountLeft <= 0) return; // 原本已空
        if (value.AmountLeft != 0) return; // 本次不是消耗到 0
        if (!string.Equals(__instance.name, "Reserve Bind", StringComparison.Ordinal)) return;
        if (!ReserveBindBridge.IsEquipped()) return;
        if (!ReserveBindBridge.TryRestore()) return;
        __instance.CollectFree(1);
    }
}
