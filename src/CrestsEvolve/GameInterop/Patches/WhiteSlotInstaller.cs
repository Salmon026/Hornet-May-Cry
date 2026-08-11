using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 在每个原版纹章顶部追加 3 个白色工具槽位（仅接受白色工具）。
/// 白色类型在 ToolItemManager.Awake 后已由 WhiteToolSystem 注册。
/// </summary>
internal static class WhiteSlotInstaller
{
    private static ManualLogSource? _log;

    public static ToolItemType? WhiteType { get; set; }
    public static bool Enabled { get; set; }

    public static void Configure(ManualLogSource log)
    {
        _log = log;
    }

    public static void Postfix(ToolItemManager __instance)
    {
        if (!Enabled || WhiteType == null) return;

        try
        {
        var slotsField = AccessTools.Field(typeof(ToolCrest), "slots");
        foreach (var crest in ToolItemManager.GetAllCrests())
        {
            var existing = slotsField.GetValue(crest) as ToolCrest.SlotInfo[] ?? System.Array.Empty<ToolCrest.SlotInfo>();
            var existingWhite = existing.Count(s => s.Type == WhiteType.Value);
            var missingWhite = Math.Max(0, 3 - existingWhite);
            if (missingWhite > 0)
            {
                // 幂等：按缺失数量补齐到 3 个白色槽，ToolItemManager.Awake 多次触发也不会重复。
                var positions = new[]
                {
                    MakeSlot(-1.5f, 4.2f),
                    MakeSlot(0f, 4.2f),
                    MakeSlot(1.5f, 4.2f),
                };
                var toAdd = positions.Take(missingWhite).ToArray();
                slotsField.SetValue(crest, existing.Concat(toAdd).ToArray());
            }

            // 重算全部槽位的方向导航（按位置最近邻），修复白槽上左右乱跳的问题。
            var afterSlots = slotsField.GetValue(crest) as ToolCrest.SlotInfo[] ?? Array.Empty<ToolCrest.SlotInfo>();
            slotsField.SetValue(crest, RecomputeNavigation(afterSlots));

            var playerData = PlayerData.instance;
            if (playerData == null) continue;

            var data = playerData.ToolEquips.GetData(crest.name);
            var slots = slotsField.GetValue(crest) as ToolCrest.SlotInfo[] ?? Array.Empty<ToolCrest.SlotInfo>();
            if (data.Slots == null)
            {
                data.Slots = new List<ToolCrestsData.SlotData>();
            }

            // 对齐存档槽位与运行时槽位：缺的补解锁空槽，多的裁掉（修复旧版本重复追加造成的错位）。
            while (data.Slots.Count < slots.Length)
            {
                data.Slots.Add(new ToolCrestsData.SlotData { IsUnlocked = true });
            }
            if (data.Slots.Count > slots.Length)
            {
                data.Slots.RemoveRange(slots.Length, data.Slots.Count - slots.Length);
            }
            SanitizeWhiteSlotDuplicates(data.Slots, slots, WhiteType.Value);
            playerData.ToolEquips.SetData(crest.name, data);
        }
        _log?.LogInfo($"[WhiteSlotInstaller] white slots added to {ToolItemManager.GetAllCrests().Count()} crests.");
        TryRefreshEquippedState();
        }
        catch (System.Exception ex)
        {
            _log?.LogError($"[WhiteSlotInstaller] failed to add white slots: {ex}");
        }
    }

    /// <summary>
    /// 白槽直接写 PlayerData.ToolEquips 后主动清 ToolItemManager.toolCache，
    /// 否则 Gameplay.XXXTool.Status.IsEquipped（走缓存）可能拿到过期 false，白槽功能不生效。
    /// </summary>
    private static void TryRefreshEquippedState()
    {
        try
        {
            ToolItemManager.RefreshEquippedState();
            ToolItemManager.SendEquippedChangedEvent(true);
        }
        catch (Exception ex)
        {
            _log?.LogWarning($"[WhiteSlotInstaller] RefreshEquippedState/SendEquippedChangedEvent failed: {ex.Message}");
        }
    }

    private static ToolCrest.SlotInfo MakeSlot(float x, float y) =>
        new()
        {
            Type = WhiteType!.Value,
            Position = new UnityEngine.Vector2(x, y),
            AttackBinding = AttackToolBinding.Neutral,
            IsLocked = false,
        };

    /// <summary>
    /// 同一个工具只能占一个白槽；旧存档/通用槽同步错误导致重复时，保留第一个并清空后续重复项。
    /// </summary>
    private static void SanitizeWhiteSlotDuplicates(
        List<ToolCrestsData.SlotData> dataSlots,
        ToolCrest.SlotInfo[] slots,
        ToolItemType whiteType)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < slots.Length && i < dataSlots.Count; i++)
        {
            if (slots[i].Type != whiteType) continue;
            var tool = dataSlots[i].EquippedTool ?? "";
            if (tool.Length == 0) continue;
            if (!seen.Add(tool))
            {
                var slot = dataSlots[i];
                slot.EquippedTool = "";
                dataSlots[i] = slot;
            }
        }
    }

    /// <summary>
    /// 按位置最近邻重算 Nav 导航索引（行为参考 BetterBeastCrest ToolSlotNavigationHelper，
    /// 该仓库无 LICENSE，本实现为独立编写）。
    /// </summary>
    private static ToolCrest.SlotInfo[] RecomputeNavigation(ToolCrest.SlotInfo[] slots)
    {
        for (var i = 0; i < slots.Length; i++)
        {
            var current = slots[i].Position;
            slots[i].NavLeftIndex = NearestInDirection(slots, i, current, Direction.Left);
            slots[i].NavRightIndex = NearestInDirection(slots, i, current, Direction.Right);
            slots[i].NavUpIndex = NearestInDirection(slots, i, current, Direction.Up);
            slots[i].NavDownIndex = NearestInDirection(slots, i, current, Direction.Down);
        }
        return slots;
    }

    private static int NearestInDirection(
        ToolCrest.SlotInfo[] slots,
        int self,
        UnityEngine.Vector2 current,
        Direction direction)
    {
        var closest = -1;
        var closestDistance = float.MaxValue;
        for (var i = 0; i < slots.Length; i++)
        {
            if (i == self) continue;
            var other = slots[i].Position;
            if (GetDirection(current, other) != direction) continue;
            var distance = UnityEngine.Vector2.Distance(current, other);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = i;
            }
        }
        return closest;
    }

    private static Direction GetDirection(UnityEngine.Vector2 from, UnityEngine.Vector2 to)
    {
        var delta = from - to;
        if (delta.x > 0 && delta.x >= Math.Abs(delta.y)) return Direction.Left;
        if (delta.x < 0 && -delta.x >= Math.Abs(delta.y)) return Direction.Right;
        if (delta.y > 0 && delta.y >= Math.Abs(delta.x)) return Direction.Down;
        if (delta.y < 0 && -delta.y >= Math.Abs(delta.x)) return Direction.Up;
        return Direction.None;
    }

    private enum Direction
    {
        None,
        Left,
        Right,
        Up,
        Down,
    }
}
