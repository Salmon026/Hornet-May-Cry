using BepInEx.Logging;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 工具页诊断补丁：只读 ToolEquips 并输出日志，不修改玩法状态。
/// 用于定位“快捷切换后蓝黄工具并集写入存档”的写入点。
/// </summary>
public static class ToolEquipsDiagnosticsPatches
{
    private static ManualLogSource? _log;

    public static void Configure(ManualLogSource log)
    {
        _log = log;
    }

    public static void SetCurrentCrestPostfix(
        InventoryToolCrestList __instance,
        InventoryToolCrest crest,
        bool doScroll,
        bool doSave)
    {
        if (_log == null || crest == null) return;
        var crestName = crest.CrestData?.name ?? crest.gameObject?.name ?? "unknown";
        ToolEquipsSnapshot.Log(_log, $"inventory-set-crest:{crestName}");
    }

    public static void GetEquippedForSlotsPostfix(InventoryToolCrest __instance)
    {
        if (_log == null || __instance == null) return;
        var crestName = __instance.CrestData?.name ?? __instance.gameObject?.name ?? "unknown";
        ToolEquipsSnapshot.Log(_log, $"inventory-load-slots:{crestName}");
    }
}
