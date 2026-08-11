using System;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using GlobalEnums;
using HarmonyLib;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 白槽工具过滤（用户需求：白槽只能带蓝/黄工具，不能带红工具和技能；白工具 Ionia 保留）。
/// 核心思路：槽位 Type getter 在手握蓝/黄/白工具时临时返回工具类型，
/// 让原版 UI 的 PlaceTool 校验、置灰、同类型导航全部一致通过；
/// CrestHasSlot 让工具列表的“可用槽位”提示也认可白槽。
/// </summary>
public static class WhiteSlotToolFilterPatch
{
    public static ToolItemType? WhiteType { get; set; }

    /// <summary>白槽罗盘激活（蓝↔黄互串装备）门控，由 ModBootstrap 注入。</summary>
    public static Func<bool>? IsCompassWhiteActive { get; set; }

    private static ManualLogSource? _log;
    private static FieldInfo? _managerField;
    private static bool _warned;

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _managerField = AccessTools.Field(typeof(InventoryToolCrestSlot), "manager");
    }

    public static void TypePostfix(InventoryToolCrestSlot __instance, ref ToolItemType __result)
    {
        if (WhiteType == null) return;
        try
        {
            var manager = _managerField?.GetValue(__instance) as InventoryItemToolManager;
            if (manager == null) return;

            ToolItem? held = manager.PickedUpTool;
            if (held == null && manager.HoveringTool != null)
            {
                held = manager.HoveringTool.ItemData;
            }
            if (held == null) return;

            if (__result == WhiteType.Value && IsAllowedInWhiteSlot(held.Type))
            {
                __result = held.Type;
                return;
            }
            if (IsCompassWhiteActive?.Invoke() == true && IsCrossColorPair(__result, held.Type))
            {
                __result = held.Type;
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static void CrestHasSlotPostfix(ToolItemType type, ref bool __result)
    {
        if (__result || WhiteType == null) return;
        try
        {
            var playerData = PlayerData.instance;
            if (playerData == null || string.IsNullOrEmpty(playerData.CurrentCrestID)) return;
            var crest = ToolItemManager.GetCrestByName(playerData.CurrentCrestID);
            if (crest == null || crest.Slots == null) return;
            if (IsCompassWhiteActive?.Invoke() == true
                && (type == ToolItemType.Blue || type == ToolItemType.Yellow)
                && crest.Slots.Any(s => s.Type == ToolItemType.Blue || s.Type == ToolItemType.Yellow))
            {
                __result = true;
                return;
            }
            if (IsAllowedInWhiteSlot(type) && crest.Slots.Any(s => s.Type == WhiteType.Value))
            {
                __result = true;
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static bool IsAllowedInWhiteSlot(ToolItemType type) =>
        WhiteType != null
        && (type == ToolItemType.Blue
            || type == ToolItemType.Yellow
            || type == WhiteType.Value);

    private static bool IsCrossColorPair(ToolItemType slotType, ToolItemType toolType) =>
        (slotType == ToolItemType.Blue && toolType == ToolItemType.Yellow)
        || (slotType == ToolItemType.Yellow && toolType == ToolItemType.Blue);

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[WhiteSlotFilter] {ex.GetType().Name}: {ex.Message}");
    }
}
