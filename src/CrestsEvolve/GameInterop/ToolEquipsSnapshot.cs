using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;

namespace CrestsEvolve.GameInterop;

/// <summary>诊断开关：Debug.ToolEquipsDiagnostics，默认关闭。</summary>
public static class ToolEquipsDiagnostics
{
    public static bool Enabled { get; set; }
}

/// <summary>
/// 只读工具槽快照：用于定位“快捷切换后蓝黄工具变成并集”的问题。
/// 只读取 PlayerData.ToolEquips，不修改任何数据。
/// </summary>
public static class ToolEquipsSnapshot
{
    public static string FormatSlots(string crestId, IReadOnlyList<string?>? slots)
    {
        var names = slots == null
            ? new List<string> { "<no-slots>" }
            : slots.Select(s => string.IsNullOrEmpty(s) ? "<empty>" : s).ToList();
        return $"{crestId}: [{string.Join(", ", names)}]";
    }

    public static IReadOnlyList<string> FindIssues(
        string crestId,
        IReadOnlyList<string?>? slots,
        int expectedSlotCount)
    {
        var issues = new List<string>();
        if (slots == null) return issues;
        if (slots.Count > expectedSlotCount)
        {
            issues.Add($"{crestId}: slot count {slots.Count} > expected {expectedSlotCount}");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < slots.Count; i++)
        {
            var tool = slots[i];
            if (string.IsNullOrEmpty(tool)) continue;
            if (!seen.Add(tool))
            {
                issues.Add($"{crestId}: duplicate tool '{tool}' at slot {i}");
            }
        }
        return issues;
    }

    public static void Log(ManualLogSource log, string context)
    {
        if (log == null || !ToolEquipsDiagnostics.Enabled) return;
        try
        {
            var player = PlayerData.instance;
            if (player == null) return;

            var crests = ToolItemManager.GetAllCrests();
            if (crests == null) return;

            foreach (var crest in crests)
            {
                if (crest == null) continue;
                var data = player.ToolEquips.GetData(crest.name);
                var slots = data.Slots?.Select(s => s.EquippedTool).ToList();
                log.LogInfo($"[ToolEquipsDiagnostics][{context}] {FormatSlots(crest.name, slots)}");
                foreach (var issue in FindIssues(crest.name, slots, crest.Slots?.Length ?? 0))
                {
                    log.LogWarning($"[ToolEquipsDiagnostics][{context}] {issue}");
                }
            }
        }
        catch (Exception ex)
        {
            log.LogWarning($"[ToolEquipsDiagnostics][{context}] snapshot failed: {ex.Message}");
        }
    }
}
