using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using CrestsEvolve.Features.Tools;
using Needleforge;
using TeamCherry.Localization;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 白色工具系统：注册白色工具类型 + Ionia + 五个白色被动工具
/// （亡者之怒/虚空之心/蜂巢之血/国王之魂/编织者之歌；贴图来自插件 Textures/）。
/// </summary>
public static class WhiteToolSystem
{
    public static ToolItemType? WhiteType { get; private set; }
    public static bool Installed { get; private set; }

    /// <summary>
    /// 查询工具是否佩戴在当前纹章的白色槽位中（白槽特殊功能唯一门控）。
    /// 找不到/未安装白槽时返回 false，调用方按“非白槽”降级。
    /// </summary>
    public static bool IsEquippedInWhiteSlot(string toolName)
    {
        if (WhiteType == null || string.IsNullOrEmpty(toolName)) return false;
        try
        {
            var playerData = PlayerData.instance;
            if (playerData == null || string.IsNullOrEmpty(playerData.CurrentCrestID)) return false;
            var crest = ToolItemManager.GetCrestByName(playerData.CurrentCrestID);
            if (crest == null || crest.Slots == null) return false;
            var data = playerData.ToolEquips.GetData(playerData.CurrentCrestID);
            if (data.Slots == null) return false;
            for (var i = 0; i < Math.Min(crest.Slots.Length, data.Slots.Count); i++)
            {
                if (crest.Slots[i].Type == WhiteType.Value
                    && string.Equals(data.Slots[i].EquippedTool, toolName, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning($"[WhiteToolSystem] white-slot query failed for '{toolName}': {ex.Message}");
        }
        return false;
    }

    public static bool TryInstall(NeedleforgeAdapter adapter, ManualLogSource log)
    {
        if (Installed) return true;
        if (!adapter.TryAddWhiteToolColor(out var type)) return false;

        var ionia = LoadIconSprite(log, "Ionia.png", ppuOverride: 200f / 0.9f);
        if (ionia == null) return false;
        if (!RegisterTool(WhiteTools.IoniaName, type, ionia, log)) return false;

        foreach (var spec in WhiteTools.Specs)
        {
            var sprite = LoadIconSprite(log, spec.TextureFile, targetWorldWidth: 1.28f);
            if (sprite == null)
            {
                log.LogWarning($"[WhiteToolSystem] texture missing for {spec.Name}; tool skipped.");
                continue;
            }
            RegisterTool(spec.Name, type, sprite, log);
        }

        WhiteType = type;
        Installed = true;
        log.LogInfo($"[WhiteToolSystem] white tools registered ({1 + WhiteTools.Specs.Count} total).");
        return true;
    }

    private static bool RegisterTool(string name, ToolItemType type, Sprite sprite, ManualLogSource log)
    {
        try
        {
            NeedleforgePlugin.AddTool(
                name,
                type,
                new LocalisedString { Key = name, Sheet = "Mods.local.crestsevolve" },
                new LocalisedString { Key = name + "Desc", Sheet = "Mods.local.crestsevolve" },
                sprite);
            log.LogInfo($"[WhiteToolSystem] white tool registered: {name}");
            return true;
        }
        catch (Exception ex)
        {
            log.LogError($"[WhiteToolSystem] register failed for {name}: {ex}");
            return false;
        }
    }

    private static Sprite? LoadIconSprite(
        ManualLogSource log,
        string fileName,
        float? ppuOverride = null,
        float targetWorldWidth = 1.28f)
    {
        var path = Path.Combine(Paths.PluginPath, "CrestsEvolve", "Textures", fileName);
        if (!File.Exists(path))
        {
            log.LogWarning($"[WhiteToolSystem] texture not found: {path}");
            return null;
        }

        try
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.Destroy(texture);
                return null;
            }
            texture.filterMode = FilterMode.Bilinear;
            var ppu = ppuOverride ?? texture.width / targetWorldWidth;
            return Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                ppu);
        }
        catch (Exception ex)
        {
            log.LogError($"[WhiteToolSystem] texture load failed for {fileName}: {ex}");
            return null;
        }
    }
}
