using HarmonyLib;
using NeedleArts.ArtTools;
using NeedleArts.Managers;
using Needleforge.Makers;

namespace NeedleArts.Patches;

[HarmonyPatch]
internal class PatchToolMaker {
    [HarmonyPatch(typeof(ToolMaker), nameof(ToolMaker.AddCustomTool), typeof(ToolItem))]
    [HarmonyPostfix]
    private static void AddToolItem(ToolItem toolItem) {
        var needleArt = NeedleArtManager.Instance.GetNeedleArtByName(toolItem.name);
        if (needleArt == null) return;
        needleArt.ToolItem = toolItem;

        (needleArt as CrestArt)?.AddUnlockTest();
    }

    [HarmonyPatch(typeof(ToolItem), nameof(ToolItem.IsCounted), MethodType.Getter)]
    [HarmonyPostfix]
    private static void RemovePercentage(ToolItem __instance, ref bool __result) {
        if (__instance.Type == NeedleArtsPlugin.ToolType()) {
            __result = false;
        }
    }
}