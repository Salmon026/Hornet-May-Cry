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

            var changed = false;
            foreach (var index in whiteIndices)
            {
                if (index >= target.Slots.Length
                    || target.Slots[index].Type != WhiteType.Value
                    || index >= targetData.Slots.Count
                    || index >= currentData.Slots.Count)
                {
                    continue;
                }
                var sourceTool = currentData.Slots[index].EquippedTool;
                if (targetData.Slots[index].EquippedTool != sourceTool)
                {
                    var slot = targetData.Slots[index];
                    slot.EquippedTool = sourceTool;
                    targetData.Slots[index] = slot;
                    changed = true;
                }
            }

            if (changed)
            {
                playerData.ToolEquips.SetData(target.name, targetData);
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
