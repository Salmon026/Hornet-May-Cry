using System;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using Needleforge;
using Needleforge.Data;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// Needleforge 0.9.0 适配器：自定义纹章/工具/颜色的唯一入口。
/// 只在 GameInterop 层引用 Needleforge API；插件未安装时相关功能自动禁用。
/// 版本以游戏内实际安装为准（已装 0.9.0，GUID io.github.needleforge）。
/// </summary>
public sealed class NeedleforgeAdapter : IDisposable
{
    public const string PluginGuid = "io.github.needleforge";

    private readonly ManualLogSource _log;

    public NeedleforgeAdapter(ManualLogSource log) => _log = log;

    public bool IsAvailable { get; private set; }
    public string? InstalledVersion { get; private set; }

    public void Initialize()
    {
        foreach (var info in Chainloader.PluginInfos.Values)
        {
            if (info.Metadata.GUID != PluginGuid) continue;

            IsAvailable = true;
            InstalledVersion = info.Metadata.Version.ToString();
            _log.LogInfo($"Needleforge adapter bound: version={InstalledVersion}");
            return;
        }

        _log.LogWarning($"Needleforge ({PluginGuid}) not found; custom crest/tool registration is disabled.");
    }

    public bool TryAddCrest(string name)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(name)) return false;
        try
        {
            NeedleforgePlugin.AddCrest(name);
            _log.LogInfo($"Needleforge crest registered: {name}");
            return true;
        }
        catch (Exception ex)
        {
            _log.LogError($"Needleforge AddCrest failed for '{name}': {ex}");
            return false;
        }
    }

    public bool TryAddTool(string name, ToolItemType type)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(name)) return false;
        try
        {
            NeedleforgePlugin.AddTool(name, type);
            _log.LogInfo($"Needleforge tool registered: {name} ({type})");
            return true;
        }
        catch (Exception ex)
        {
            _log.LogError($"Needleforge AddTool failed for '{name}': {ex}");
            return false;
        }
    }

    public bool TryAddToolColor(string name, Color color, bool isAttackType = false)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(name)) return false;
        try
        {
            NeedleforgePlugin.AddToolColor(name, color, isAttackType);
            _log.LogInfo($"Needleforge tool color registered: {name}");
            return true;
        }
        catch (Exception ex)
        {
            _log.LogError($"Needleforge AddToolColor failed for '{name}': {ex}");
            return false;
        }
    }

    public ToolData? GetToolDataByName(string name) =>
        IsAvailable ? NeedleforgePlugin.GetToolDataByName(name) : null;

    public void Dispose() { }
}
