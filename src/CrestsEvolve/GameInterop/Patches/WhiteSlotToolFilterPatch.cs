using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;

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
    private static AccessTools.FieldRef<InventoryToolCrestSlot, InventoryItemToolManager>? _managerRef;
    private static AccessTools.FieldRef<InventoryItemToolManager, InventoryItemGrid>? _toolListRef;
    private static Func<InventoryItemToolManager, InventoryToolCrestSlot>? _selectedSlotGetter;
    private static Action<InventoryItemToolManager, InventoryToolCrestSlot>? _selectedSlotSetter;
    private static Func<InventoryItemToolManager, InventoryItemToolManager.EquipStates>? _equipStateGetter;
    private static Action<InventoryItemToolManager, InventoryItemToolManager.EquipStates>? _equipStateSetter;
    private static Func<InventoryItemToolManager, ToolItem>? _pickedUpToolGetter;
    private static Action<InventoryItemToolManager, ToolItem>? _pickedUpToolSetter;
    private static Func<InventoryItemToolManager, InventoryItemTool>? _hoveringToolGetter;
    private static AccessTools.FieldRef<InventoryItemTool, SpriteRenderer>? _toolItemIconRef;
    private static AccessTools.FieldRef<InventoryItemTool, InventoryItemToolManager>? _toolManagerRef;
    private static FieldInfo? _listSectionHeadersField;
    private static PropertyInfo? _headerColorProp;
    private static AccessTools.FieldRef<InventoryToolCrestSlot, ToolCrest.SlotInfo>? _slotInfoRef;
    private static bool _warned;

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        try
        {
            _managerRef = AccessTools.FieldRefAccess<InventoryToolCrestSlot, InventoryItemToolManager>("manager");
            _toolListRef = AccessTools.FieldRefAccess<InventoryItemToolManager, InventoryItemGrid>("toolList");
            var selectedSlotProp = AccessTools.Property(typeof(InventoryItemToolManager), "SelectedSlot");
            if (selectedSlotProp != null)
            {
                _selectedSlotGetter = (Func<InventoryItemToolManager, InventoryToolCrestSlot>)
                    selectedSlotProp.GetGetMethod(true).CreateDelegate(typeof(Func<InventoryItemToolManager, InventoryToolCrestSlot>));
                _selectedSlotSetter = (Action<InventoryItemToolManager, InventoryToolCrestSlot>)
                    selectedSlotProp.GetSetMethod(true).CreateDelegate(typeof(Action<InventoryItemToolManager, InventoryToolCrestSlot>));
            }
            var equipStateProp = AccessTools.Property(typeof(InventoryItemToolManager), "EquipState");
            if (equipStateProp != null)
            {
                _equipStateGetter = (Func<InventoryItemToolManager, InventoryItemToolManager.EquipStates>)
                    equipStateProp.GetGetMethod(true).CreateDelegate(typeof(Func<InventoryItemToolManager, InventoryItemToolManager.EquipStates>));
                _equipStateSetter = (Action<InventoryItemToolManager, InventoryItemToolManager.EquipStates>)
                    equipStateProp.GetSetMethod(true).CreateDelegate(typeof(Action<InventoryItemToolManager, InventoryItemToolManager.EquipStates>));
            }
            var pickedUpProp = AccessTools.Property(typeof(InventoryItemToolManager), "PickedUpTool");
            _pickedUpToolGetter = pickedUpProp == null
                ? null
                : (Func<InventoryItemToolManager, ToolItem>)pickedUpProp.GetGetMethod(true)
                    .CreateDelegate(typeof(Func<InventoryItemToolManager, ToolItem>));
            _pickedUpToolSetter = pickedUpProp == null
                ? null
                : (Action<InventoryItemToolManager, ToolItem>)pickedUpProp.GetSetMethod(true)
                    .CreateDelegate(typeof(Action<InventoryItemToolManager, ToolItem>));
            var hoveringProp = AccessTools.Property(typeof(InventoryItemToolManager), "HoveringTool");
            _hoveringToolGetter = hoveringProp == null
                ? null
                : (Func<InventoryItemToolManager, InventoryItemTool>)hoveringProp.GetGetMethod(true)
                    .CreateDelegate(typeof(Func<InventoryItemToolManager, InventoryItemTool>));
            _toolItemIconRef = AccessTools.FieldRefAccess<InventoryItemTool, SpriteRenderer>("itemIcon");
            _toolManagerRef = AccessTools.FieldRefAccess<InventoryItemTool, InventoryItemToolManager>("manager");
            _listSectionHeadersField = AccessTools.Field(typeof(InventoryItemToolManager), "listSectionHeaders");
            _headerColorProp = _listSectionHeadersField?.FieldType.GetElementType()?.GetProperty("Color");
            _slotInfoRef = AccessTools.FieldRefAccess<InventoryToolCrestSlot, ToolCrest.SlotInfo>("slotInfo");
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static void TypePostfix(InventoryToolCrestSlot __instance, ref ToolItemType __result)
    {
        if (WhiteType == null) return;
        try
        {
            var compassActive = IsCompassWhiteActive?.Invoke() ?? false;
            if (__result != WhiteType.Value && !compassActive) return;

            var managerRef = _managerRef;
            if (managerRef == null) return;
            var manager = managerRef(__instance);
            if (manager == null) return;

            ToolItem? held = _pickedUpToolGetter?.Invoke(manager);
            if (held == null
                && manager.EquipState != InventoryItemToolManager.EquipStates.SelectTool
                && _hoveringToolGetter?.Invoke(manager) is { } hovering)
            {
                held = hovering.ItemData;
            }
            if (held == null) return;

            if (__result == WhiteType.Value && IsAllowedInWhiteSlot(held.Type))
            {
                __result = held.Type;
                return;
            }
            if (compassActive && IsCrossColorPair(__result, held.Type))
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

    /// <summary>
    /// 从空白槽开始选择工具时，允许蓝/黄/白工具进入候选列表。
    /// 原版 StartSelection 只按 slot.Type（白色）过滤，蓝黄工具因此无法被选中。
    /// </summary>
    public static bool StartSelectionPrefix(InventoryItemToolManager __instance, InventoryToolCrestSlot slot)
    {
        if (WhiteType == null || slot == null || !IsWhiteSlot(slot)) return true;
        try
        {
            if (_selectedSlotGetter == null || _selectedSlotSetter == null
                || _equipStateGetter == null || _equipStateSetter == null)
            {
                return true;
            }
            var toolListRef = _toolListRef;
            if (toolListRef == null) return false;
            var toolList = toolListRef(__instance);
            if (toolList == null) return false;

            var listItems = toolList.GetListItems(
                (InventoryItemTool toolItem) => IsAllowedInWhiteSlot(toolItem.ToolType));
            var available = listItems
                .Where(toolItem => !InventoryItemToolManager.IsToolEquipped(toolItem.ItemData))
                .ToList();
            var first = available.Count > 0 ? available[0] : (listItems.Count > 0 ? listItems[0] : null);
            if (first == null) return false;

            _selectedSlotSetter(__instance, slot);
            _equipStateSetter(__instance, InventoryItemToolManager.EquipStates.SelectTool);
            __instance.PlayMoveSound();
            __instance.SetSelected(first, null);
            __instance.RefreshTools();
            return false;
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return true;
        }
    }

    /// <summary>
    /// 白槽选择蓝/黄/白工具后完成装备；原版 EndSelection 要求槽类型与工具类型一致。
    /// </summary>
    public static bool EndSelectionPrefix(InventoryItemToolManager __instance, InventoryItemTool tool)
    {
        var slot = __instance.SelectedSlot;
        if (WhiteType == null || slot == null || slot.Type != WhiteType.Value) return true;
        try
        {
            if (_selectedSlotSetter == null || _equipStateSetter == null) return true;
            if (tool == null || tool.ItemData == null || !IsAllowedInWhiteSlot(tool.ToolType)) return true;

            slot.SetEquipped(tool.ItemData, isManual: true, refreshTools: true);
            try
            {
                // 白槽装备直接写 ToolEquips；主动刷新缓存，保证功能层 Status.IsEquipped 立即一致。
                ToolItemManager.RefreshEquippedState();
            }
            catch (Exception ex)
            {
                WarnOnce(ex);
            }
            try
            {
                // 白槽装备后立即广播工具装备变化，HUD/被动驱动无需等下一次场景或换纹章。
                ToolItemManager.SendEquippedChangedEvent(true);
            }
            catch (Exception ex)
            {
                WarnOnce(ex);
            }
            __instance.PlayMoveSound();
            __instance.SetSelected(slot, null);
            _selectedSlotSetter?.Invoke(__instance, null!);
            _equipStateSetter?.Invoke(__instance, InventoryItemToolManager.EquipStates.None);
            __instance.RefreshTools();
            return false;
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return true;
        }
    }

    /// <summary>白槽对蓝/黄工具不再判为“无效槽位”，未锁定即可作为导航目标。</summary>
    public static void IsSlotInvalidPostfix(
        ToolItemType type,
        InventoryToolCrestSlot nextSlot,
        ref bool __result)
    {
        if (!__result || WhiteType == null || nextSlot == null || !IsWhiteSlot(nextSlot)) return;
        if (!IsAllowedInWhiteSlot(type)) return;
        try
        {
            var managerRef = _managerRef;
            var manager = managerRef == null ? null : managerRef(nextSlot);
            __result = nextSlot.IsLocked
                && (manager == null || !manager.CanUnlockSlot);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    /// <summary>
    /// 白槽处于选择状态时，蓝/黄（以及白色自定义）工具区段保持高亮；
    /// 原版 RefreshTools 只高亮 SelectedSlot.Type 对应的区段。
    /// </summary>
    public static void RefreshToolsPostfix(InventoryItemToolManager __instance)
    {
        if (WhiteType == null
            || __instance.SelectedSlot == null
            || !IsWhiteSlot(__instance.SelectedSlot)
            || _listSectionHeadersField == null
            || _headerColorProp == null)
        {
            return;
        }

        var headers = _listSectionHeadersField.GetValue(__instance) as Array;
        if (headers == null) return;
        for (var i = 0; i < headers.Length; i++)
        {
            var allowed = i == (int)ToolItemType.Blue
                || i == (int)ToolItemType.Yellow
                || i == (int)WhiteType.Value;
            var header = headers.GetValue(i);
            if (header == null) continue;
            var color = (Color)_headerColorProp.GetValue(header);
            var targetAlpha = allowed ? 1f : 0.5f;
            if (Mathf.Approximately(color.a, targetAlpha)) continue;
            color.a = targetAlpha;
            _headerColorProp.SetValue(header, color);
        }
    }

    /// <summary>
    /// 白槽选择工具时，工具图标不再因“槽类型 != 工具类型”而变灰。
    /// </summary>
    public static void UpdateEquippedDisplayPostfix(InventoryItemTool __instance)
    {
        var managerRef = _toolManagerRef;
        var manager = managerRef == null ? null : managerRef(__instance);
        if (WhiteType == null
            || manager?.SelectedSlot == null
            || !IsWhiteSlot(manager.SelectedSlot)
            || !IsAllowedInWhiteSlot(__instance.ToolType))
        {
            return;
        }

        var iconRef = _toolItemIconRef;
        var icon = iconRef == null ? null : iconRef(__instance);
        if (icon != null) icon.color = Color.white;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(
        typeof(InventoryItemSelectableDirectional),
        nameof(InventoryItemSelectableDirectional.GetNextSelectable),
        new[] { typeof(InventoryItemManager.SelectionDirection) })]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static InventoryItemSelectable BaseGetNextSelectable(
        InventoryItemTool instance,
        InventoryItemManager.SelectionDirection direction) => null!;

    /// <summary>
    /// 白槽选择状态下允许光标在蓝/黄/白工具之间移动；
    /// 原版 GetNextSelectable 在下一个工具类型 != SelectedSlot.Type 时返回自身（卡住）。
    /// </summary>
    public static void ToolGetNextSelectablePostfix(
        InventoryItemTool __instance,
        InventoryItemManager.SelectionDirection direction,
        ref InventoryItemSelectable __result)
    {
        var managerRef = _toolManagerRef;
        var manager = managerRef == null ? null : managerRef(__instance);
        if (WhiteType == null
            || manager?.SelectedSlot == null
            || !IsWhiteSlot(manager.SelectedSlot)
            || manager.EquipState != InventoryItemToolManager.EquipStates.SelectTool)
        {
            return;
        }

        var next = BaseGetNextSelectable(__instance, direction);
        var nextTool = next as InventoryItemTool;
        __result = nextTool == null || IsAllowedInWhiteSlot(nextTool.ToolType) ? next : __instance;
    }

    /// <summary>白色工具只能进白槽：拦截 PlaceTool，防止白工具被放进蓝/黄/红槽。</summary>
    public static bool PlaceToolPrefix(InventoryItemToolManager __instance, InventoryToolCrestSlot slot, bool isManual)
    {
        if (WhiteType == null || slot == null) return true;
        try
        {
            var picked = _pickedUpToolGetter?.Invoke(__instance);
            if (picked == null || picked.Type != WhiteType.Value) return true;
            if (IsWhiteSlot(slot)) return true;

            // 取消本次放置（等同于原版取消拾取）：白色工具不允许进非白槽。
            _pickedUpToolSetter?.Invoke(__instance, null!);
            _equipStateSetter?.Invoke(__instance, InventoryItemToolManager.EquipStates.None);
            __instance.PlayMoveSound();
            return false;
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return true;
        }
    }

    private static bool IsAllowedInWhiteSlot(ToolItemType type) =>
        WhiteType != null
        && (type == ToolItemType.Blue
            || type == ToolItemType.Yellow
            || type == WhiteType.Value);

    private static bool IsWhiteSlot(InventoryToolCrestSlot? slot)
    {
        if (slot == null || WhiteType == null) return false;
        var refAccess = _slotInfoRef;
        if (refAccess == null) return false;
        try
        {
            ref var info = ref refAccess(slot);
            return info.Type == WhiteType.Value;
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return false;
        }
    }

    /// <summary>
    /// White-slot equip/unequip cache refresh (single owner for all placement paths).
    /// Needleforge's MultiColorEndSelection handles placement; this postfix keeps the
    /// ToolItemManager tool cache and equipped-changed event in sync afterwards.
    /// </summary>
    public static void SetEquippedPostfix(
        InventoryToolCrestSlot __instance,
        ToolItem toolItem,
        bool isManual,
        bool refreshTools)
    {
        if (!IsWhiteSlot(__instance)) return;
        if (!isManual) return; // 背包/换纹章的初始化显示不算手动装备，避免 HUD 被半成品状态反复刷新
        try
        {
            ToolItemManager.RefreshEquippedState();
            ToolItemManager.SendEquippedChangedEvent(true);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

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
