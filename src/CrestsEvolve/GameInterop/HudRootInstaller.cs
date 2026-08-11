using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 仿照 Needleforge AddHudRootsAndAnims：在 BindOrbHudFrame.Awake 后创建
/// CrestsEvolveHUDRoot（不注册假纹章）。
/// </summary>
internal static class HudRootInstaller
{
    private static StatusIconHostConfig? _config;
    private static StatusIconTextureService? _textures;
    private static ManualLogSource? _log;

    public static void Configure(
        StatusIconHostConfig config,
        StatusIconTextureService textures,
        ManualLogSource log)
    {
        _config = config;
        _textures = textures;
        _log = log;
    }

    public static void Postfix(BindOrbHudFrame __instance)
    {
        if (_config == null || _textures == null) return;

        var row = ToolRowLocator.Resolve(_config.RowAnchorPath, __instance.transform);
        if (row != null)
        {
            // 直接挂在原版工具行容器上：图标作为其直接子物体，由 TransformLayoutGrid 自动排布。
            var host = row.gameObject.AddComponent<HudStatusIconHost>();
            host.Configure(_config, __instance.transform, _textures, _log!, row);
            _log?.LogInfo($"[HudStatusIconHost] attached to row container: {BuildPath(row)}");
            return;
        }

        var root = new GameObject("CrestsEvolveHUDRoot") { layer = (int)GlobalEnums.PhysLayers.UI };
        root.transform.SetParent(__instance.transform, false);
        root.transform.localScale = Vector3.one;
        root.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        var position = root.transform.localPosition;
        position.z = -0.0001f;
        root.transform.localPosition = position;

        var fallbackHost = root.AddComponent<HudStatusIconHost>();
        fallbackHost.Configure(_config, __instance.transform, _textures, _log!, null);
        _log?.LogInfo("[HudStatusIconHost] no row container found; created CrestsEvolveHUDRoot fallback under BindOrbHudFrame.");
    }

    private static string BuildPath(Transform transform)
    {
        var names = new System.Collections.Generic.List<string>();
        var current = transform;
        while (current != null)
        {
            names.Add(current.name);
            current = current.parent;
        }
        names.Reverse();
        return string.Join("/", names);
    }
}
