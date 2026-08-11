using System;
using BepInEx.Logging;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 建筑师工具修复（ARC-002）：任意原版补弹入口（TryReplenishTools）触发后，
/// 把其他纹章已装备工具直接修复到满（不扣费，U；费用链证据拿到后再补半价）。
/// </summary>
public static class ArchitectToolRepairPatch
{
    private static ManualLogSource? _log;
    private static bool _warned;

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _warned = false;
    }

    public static void Postfix()
    {
        if (!ArchitectPassiveBridge.IsToolRepairActive()) return;
        try
        {
            var player = PlayerData.instance;
            if (player == null || string.IsNullOrEmpty(player.CurrentCrestID)) return;

            var crests = ToolItemManager.GetAllCrests();
            if (crests == null) return;

            foreach (var crest in crests)
            {
                if (crest == null) continue;
                var crestId = crest.name;
                if (string.IsNullOrEmpty(crestId) ||
                    string.Equals(crestId, player.CurrentCrestID, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var tools = ToolItemManager.GetEquippedToolsForCrest(crestId);
                if (tools == null) continue;
                foreach (var tool in tools)
                {
                    if (tool == null) continue;
                    var data = player.GetToolData(tool.name);
                    var full = ToolItemManager.GetToolStorageAmount(tool);
                    if (tool is ToolItemStatesLiquid liquid)
                    {
                        // 液体系工具（Flea Brew/生质液瓶等）还要补满 refills 才算是“满”。
                        liquid.RefillRefills(showPopup: false);
                        _log?.LogDebug($"[ArchitectToolRepair] liquid refills reset for {tool.name} ({crestId}).");
                    }
                    if (data.AmountLeft < full)
                    {
                        data.AmountLeft = full;
                        player.SetToolData(tool.name, data);
                    }
                    _log?.LogDebug($"[ArchitectToolRepair] repaired {tool.name} ({crestId}) to {full}.");
                }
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
        _log?.LogWarning($"[ArchitectToolRepair] {ex.GetType().Name}: {ex.Message}");
    }
}
