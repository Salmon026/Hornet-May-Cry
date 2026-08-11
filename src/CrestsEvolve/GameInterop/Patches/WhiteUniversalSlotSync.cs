using System;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 白槽通用化：切换纹章前，把当前纹章白槽的装备复制到目标纹章白槽，
/// 实现“原版左侧通用槽位”语义（切换纹章后 3 个白槽佩戴的工具不变）。
/// </summary>
public static class WhiteUniversalSlotSync
{
    public static ToolItemType? WhiteType { get; set; }

    private static ManualLogSource? _log;
    private static bool _warned;

    public static void Configure(ManualLogSource log)
    {
        _log = log;
    }

    public static void Prefix(string crestId)
    {
        if (WhiteType == null || string.IsNullOrEmpty(crestId)) return;
        try
        {
            var playerData = PlayerData.instance;
            if (playerData == null || string.IsNullOrEmpty(playerData.CurrentCrestID)) return;
            if (string.Equals(playerData.CurrentCrestID, crestId, StringComparison.OrdinalIgnoreCase)) return;

            var current = ToolItemManager.GetCrestByName(playerData.CurrentCrestID);
            var target = ToolItemManager.GetCrestByName(crestId);
            if (current == null || target == null || current.Slots == null || target.Slots == null) return;

            var whiteIndices = Enumerable.Range(0, current.Slots.Length)
                .Where(i => current.Slots[i].Type == WhiteType.Value)
                .ToArray();
            if (whiteIndices.Length == 0) return;

            var currentData = playerData.ToolEquips.GetData(current.name);
            var targetData = playerData.ToolEquips.GetData(target.name);
            if (currentData.Slots == null || targetData.Slots == null) return;

            var targetWhiteIndices = Enumerable.Range(0, target.Slots.Length)
                .Where(i => target.Slots[i].Type == WhiteType.Value)
                .ToArray();
            var changed = false;

            // 先清空目标白槽，避免旧存档/旧同步造成的同一工具重复占位。
            foreach (var targetIndex in targetWhiteIndices)
            {
                if (targetIndex >= targetData.Slots.Count) continue;
                var slot = targetData.Slots[targetIndex];
                if (slot.EquippedTool != "")
                {
                    slot.EquippedTool = "";
                    targetData.Slots[targetIndex] = slot;
                    changed = true;
                }
            }

            // 按“第几个白槽”对应复制，而不是按原始槽位索引，避免各纹章普通槽数量不同导致错位。
            var copyCount = Math.Min(whiteIndices.Length, targetWhiteIndices.Length);
            for (var k = 0; k < copyCount; k++)
            {
                var sourceIndex = whiteIndices[k];
                var targetIndex = targetWhiteIndices[k];
                if (sourceIndex >= currentData.Slots.Count || targetIndex >= targetData.Slots.Count) continue;
                var sourceTool = currentData.Slots[sourceIndex].EquippedTool;
                var slot = targetData.Slots[targetIndex];
                if (slot.EquippedTool != sourceTool)
                {
                    slot.EquippedTool = sourceTool;
                    targetData.Slots[targetIndex] = slot;
                    changed = true;
                }
            }

            if (changed)
            {
                playerData.ToolEquips.SetData(target.name, targetData);
                ToolItemManager.RefreshEquippedState();
                ToolItemManager.SendEquippedChangedEvent(true);
                _log?.LogDebug($"[WhiteUniversalSlot] synced {whiteIndices.Length} white slots to '{target.name}'.");
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[WhiteUniversalSlot] {ex.GetType().Name}: {ex.Message}");
    }
}
