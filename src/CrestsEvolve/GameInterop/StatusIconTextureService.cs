using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using CrestsEvolve.Features.StatusIcons;
using CrestsEvolve.Features.Tools;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 状态图标贴图服务：运行时生成占位贴图；支持插件目录 PNG 覆盖；game: 来源预留探针。
/// 不打包分发任何原版游戏贴图。
/// </summary>
public sealed class StatusIconTextureService : IDisposable
{
    private const int TextureSize = 64;
    private const float PixelsPerUnit = 100f;

    private readonly ManualLogSource _log;
    private readonly StatusIconOptions _options;
    private readonly Dictionary<string, Sprite> _icons = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Color> _ringColors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Color> _iconTints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _hudVariants = new(StringComparer.Ordinal);
    private readonly List<Texture2D> _ownedTextures = new();
    private Sprite? _ringSprite;

    public StatusIconTextureService(ManualLogSource log, StatusIconOptions options)
    {
        _log = log;
        _options = options;
    }

    public Sprite RingSprite => _ringSprite ??= CreateRingSprite();

    public bool IsIconEnabled(string key) => _options.GetIcon(key).Enabled;

    /// <summary>
    /// 中心图标缩放：游戏原版 HUD 贴图 1.4，背包贴图回退 0.7（RadialHudIcon 硬编码），
    /// 占位/外部 PNG 用 1.0。
    /// </summary>
    public float GetIconScale(string key)
    {
        // 白色被动工具：对比电刑（正常贴图 1.0）先 0.9 倍，再整体缩到当前 0.85 倍。
        if (WhiteTools.IsWhiteToolIconKey(key)) return 0.9f * 0.85f;
        return _hudVariants.TryGetValue(key, out var isHudVariant)
            ? (isHudVariant ? 1.4f : 0.7f)
            : 1.0f;
    }

    public Color GetIconTint(string key)
    {
        if (_iconTints.TryGetValue(key, out var cached)) return cached;
        var color = ParseColor(_options.GetIcon(key).IconColorHex, Color.white);
        _iconTints[key] = color;
        return color;
    }

    public Sprite GetIconSprite(string key)
    {
        if (_icons.TryGetValue(key, out var cached)) return cached;

        var source = _options.GetIcon(key).Texture;
        Sprite sprite;
        if (string.IsNullOrWhiteSpace(source) || source == "placeholder")
        {
            sprite = CreatePlaceholderSprite(key, GetRingColor(key));
            _hudVariants[key] = false;
        }
        else if (source.StartsWith("game:", StringComparison.OrdinalIgnoreCase))
        {
            var gameKey = source.Substring("game:".Length).Trim();
            if (gameKey.StartsWith("tool:", StringComparison.OrdinalIgnoreCase))
                gameKey = gameKey.Substring("tool:".Length).Trim();
            sprite = LoadGameToolSprite(gameKey, key) ?? CreatePlaceholderSprite(key, GetRingColor(key));
        }
        else
        {
            sprite = LoadPngSprite(key, source) ?? CreatePlaceholderSprite(key, GetRingColor(key));
            _hudVariants[key] = false;
        }

        _icons[key] = sprite;
        return sprite;
    }

    public Color GetRingColor(string key)
    {
        if (_ringColors.TryGetValue(key, out var cached)) return cached;
        var color = ParseColor(_options.GetIcon(key).ColorHex, Color.white);
        _ringColors[key] = color;
        return color;
    }

    public void Dispose()
    {
        foreach (var texture in _ownedTextures)
        {
            if (texture != null) UnityEngine.Object.Destroy(texture);
        }
        _ownedTextures.Clear();
        _icons.Clear();
        _ringSprite = null;
    }

    private Sprite? LoadPngSprite(string key, string path)
    {
        var fullPath = Path.IsPathRooted(path)
            ? path
            : Path.Combine(Paths.PluginPath, "CrestsEvolve", "Textures", path);

        if (!File.Exists(fullPath))
        {
            _log.LogWarning($"[StatusIcons] texture file not found for '{key}': {fullPath}; using placeholder.");
            return null;
        }

        try
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(fullPath)))
            {
                _log.LogWarning($"[StatusIcons] failed to decode '{fullPath}' for '{key}'; using placeholder.");
                UnityEngine.Object.Destroy(texture);
                return null;
            }
            texture.filterMode = FilterMode.Bilinear;
            _ownedTextures.Add(texture);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }
        catch (Exception ex)
        {
            _log.LogError($"[StatusIcons] loading '{fullPath}' for '{key}' failed: {ex}");
            return null;
        }
    }

    private Sprite? LoadGameToolSprite(string toolName, string key)
    {
        if (string.IsNullOrWhiteSpace(toolName))
        {
            _log.LogWarning($"[StatusIcons] empty game tool name for '{key}'; using placeholder.");
            return null;
        }

        try
        {
            var tool = ToolItemManager.GetToolByName(toolName);
            if (tool == null)
            {
                _log.LogWarning($"[StatusIcons] game tool '{toolName}' not found for '{key}'; using placeholder.");
                return null;
            }

            var sprite = tool.GetHudSprite(ToolItem.IconVariants.Default);
            var source = "GetHudSprite(Default)";
            if (sprite == null)
            {
                // 与游戏 ToolHudIcon 的回退链一致：默认 HUD 变体缺失时使用背包贴图。
                sprite = tool.InventorySpriteModified;
                source = "InventorySpriteModified";
            }
            if (sprite == null)
            {
                sprite = tool.InventorySpriteBase;
                source = "InventorySpriteBase";
            }
            if (sprite == null)
            {
                _log.LogWarning($"[StatusIcons] game tool '{toolName}' has no HUD sprite for '{key}'; using placeholder.");
                return null;
            }

            _log.LogInfo($"[StatusIcons][probe] game sprite bound: {key} <- tool '{toolName}' type={tool.GetType().Name} via {source} sprite '{sprite.name}'");
            _hudVariants[key] = source == "GetHudSprite(Default)";
            return sprite;
        }
        catch (Exception ex)
        {
            _log.LogError($"[StatusIcons] loading game tool sprite '{toolName}' for '{key}' failed: {ex}");
            return null;
        }
    }

    private Sprite CreatePlaceholderSprite(string key, Color color)
    {
        var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        _ownedTextures.Add(texture);
        var center = new Vector2((TextureSize - 1) / 2f, (TextureSize - 1) / 2f);
        var radius = TextureSize / 2f - 2f;
        var pixels = new Color[TextureSize * TextureSize];
        for (var y = 0; y < TextureSize; y++)
        {
            for (var x = 0; x < TextureSize; x++)
            {
                var distance = Vector2.Distance(new Vector2(x, y), center);
                var alpha = distance <= radius ? 1f : 0f;
                pixels[y * TextureSize + x] = new Color(color.r, color.g, color.b, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;
        return Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }

    private Sprite CreateRingSprite()
    {
        var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        _ownedTextures.Add(texture);
        var center = new Vector2((TextureSize - 1) / 2f, (TextureSize - 1) / 2f);
        const float outerRadius = TextureSize / 2f - 2f;
        const float innerRadius = outerRadius - 9f;
        var pixels = new Color[TextureSize * TextureSize];
        for (var y = 0; y < TextureSize; y++)
        {
            for (var x = 0; x < TextureSize; x++)
            {
                var distance = Vector2.Distance(new Vector2(x, y), center);
                var alpha = distance <= outerRadius && distance >= innerRadius ? 1f : 0f;
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;
        return Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }

    private static Color ParseColor(string hex, Color fallback) =>
        ColorUtility.TryParseHtmlString(hex, out var color) ? color : fallback;
}
