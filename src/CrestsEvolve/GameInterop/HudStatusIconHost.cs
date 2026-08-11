using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using CrestsEvolve.Core.UI;
using CrestsEvolve.UI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace CrestsEvolve.GameInterop;

public sealed class StatusIconHostConfig
{
    public string RowAnchorPath { get; set; } = "auto";
    public Vector3 FallbackOffset { get; set; } = new(0f, -2.2f, 0f);
    public float Spacing { get; set; } = 1.1f;
    public bool LogHierarchyProbe { get; set; } = true;

    public static bool TryParseOffset(string text, out Vector3 offset)
    {
        offset = Vector3.zero;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Split(',');
        if (parts.Length < 2 || !float.TryParse(parts[0], out var x) || !float.TryParse(parts[1], out var y)) return false;
        var z = parts.Length > 2 && float.TryParse(parts[2], out var parsedZ) ? parsedZ : 0f;
        offset = new Vector3(x, y, z);
        return true;
    }
}

/// <summary>
/// 挂在 CrestsEvolveHUDRoot 上的状态图标渲染器：复刻 RadialHudIcon 的
/// “SpriteRenderer 中心图标 + UI.Image 圆环”视觉，只消费 StatusIconProjection。
/// </summary>
public sealed class HudStatusIconHost : MonoBehaviour, IStatusIconPresenter
{
    public static HudStatusIconHost? Instance { get; private set; }

    private StatusIconHostConfig _config = new();
    private Transform? _hudFrame;
    private Transform? _rowAnchor;
    private TransformLayoutGrid? _grid;
    private bool _gridManaged;
    private StatusIconTextureService? _textures;
    private ManualLogSource? _log;
    private readonly Dictionary<string, IconView> _icons = new(StringComparer.Ordinal);
    private HashSet<string> _visibleKeys = new(StringComparer.Ordinal);
    private long _lastRevision = -1;
    private Sprite? _nativeRingSprite;
    private Transform? _templateRoot;
    private string? _templateIconPath;
    private string? _templateFillPath;
    private string? _templateBgPath;
    private bool _rowProbeLogged;
    private bool _toolsAppeared;

    private void Awake()
    {
        Instance = this;
        EventRegister.GetRegisterGuaranteed(gameObject, "TOOL EQUIPS CHANGED").ReceivedEvent += RebuildLayout;
        EventRegister.GetRegisterGuaranteed(gameObject, "POST TOOL EQUIPS CHANGED").ReceivedEvent += RebuildLayout;
        EventRegister.GetRegisterGuaranteed(gameObject, "TOOLS APPEAR").ReceivedEvent += OnToolsAppear;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Configure(
        StatusIconHostConfig config,
        Transform hudFrame,
        StatusIconTextureService textures,
        ManualLogSource log,
        Transform? rowAnchor)
    {
        _config = config ?? new StatusIconHostConfig();
        _hudFrame = hudFrame;
        _textures = textures;
        _log = log;

        if (_config.LogHierarchyProbe)
        {
            LogHierarchy(hudFrame, 0, 3);
            LogSiblingOverview(hudFrame.parent, "Bind Orb parent");
            LogSiblingOverview(hudFrame.parent?.parent, "Bind Orb grandparent");
        }

        if (rowAnchor != null)
        {
            AttachToRow(rowAnchor);
            LogRowStructure("hud-created");
            // 宿主要是晚于原生 TOOLS APPEAR 创建（极少见），只要原生工具图标
            // 已经处于激活状态，就视为 HUD 已出现，避免图标永不显示。
            foreach (Transform child in rowAnchor)
            {
                if (child.GetComponent<ToolHudIcon>() != null && child.gameObject.activeInHierarchy)
                {
                    _toolsAppeared = true;
                    break;
                }
            }
        }
        else
        {
            transform.localPosition = _config.FallbackOffset;
            _log?.LogInfo("[HudStatusIconHost][probe] no vanilla tool row detected; using fallback offset.");
        }

        // HUD 可能晚于初始投影创建；创建后立即拉取当前快照。
        StatusIconProjector.Current?.Refresh();
    }

    public void Present(StatusIconProjection projection)
    {
        if (projection.Revision == _lastRevision) return;
        // 跟随原生 HUD 的 TOOLS APPEAR 再创建/显示图标，避免在开局动画前提前出现。
        if (!_toolsAppeared) return;
        _lastRevision = projection.Revision;

        var enabled = projection.Icons
            .Where(state => _textures == null || _textures.IsIconEnabled(state.Key))
            .ToList();
        var enabledKeys = new HashSet<string>(enabled.Select(i => i.Key), StringComparer.Ordinal);
        foreach (var existing in _icons.Keys.ToList())
        {
            if (!enabledKeys.Contains(existing))
            {
                Destroy(_icons[existing].Root);
                _icons.Remove(existing);
            }
        }

        var visibleKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var state in enabled)
        {
            // 懒创建：只有真正需要显示时才克隆原版图标，避免一开始挂 60 个隐藏克隆拖慢 HUD。
            if (state.Visible)
            {
                visibleKeys.Add(state.Key);
                EnsureIcon(state.Key);
                if (_icons.TryGetValue(state.Key, out var view))
                    view.Set(state);
            }
            else if (_icons.TryGetValue(state.Key, out var hidden))
            {
                Destroy(hidden.Root);
                _icons.Remove(state.Key);
            }
        }

        // 只有可见集合变化才重排；数值变化（圆环刻度/文字）不触发整行布局。
        if (!_visibleKeys.SetEquals(visibleKeys))
        {
            _visibleKeys = visibleKeys;
            RebuildLayout();
        }
    }

    public void Hide()
    {
        foreach (var view in _icons.Values) Destroy(view.Root);
        _icons.Clear();
        _visibleKeys.Clear();
        _lastRevision = -1;
    }

    private void OnToolsAppear()
    {
        _toolsAppeared = true;
        StatusIconProjector.Current?.Refresh();
        RebuildLayout();
    }

    private void EnsureIcon(string key)
    {
        if (_icons.ContainsKey(key) || _textures == null) return;

        if (TryCreateNativeIcon(key)) return;

        var layer = _hudFrame != null ? _hudFrame.gameObject.layer : 5;

        var root = new GameObject($"CE_Icon_{key}") { layer = layer };
        root.transform.SetParent(transform, false);
        root.transform.localScale = Vector3.one;

        var iconGo = new GameObject("Icon") { layer = layer };
        iconGo.transform.SetParent(root.transform, false);
        var icon = iconGo.AddComponent<SpriteRenderer>();
        icon.sprite = _textures!.GetIconSprite(key);
        icon.sortingOrder = 10;
        var iconScale = _textures!.GetIconScale(key);
        iconGo.transform.localScale = new Vector3(iconScale, iconScale, 1f);

        var ringBg = CreateRingImage(root.transform, layer);
        var ringFill = CreateRingImage(root.transform, layer);

        _icons[key] = new IconView(
            root,
            icon,
            ringFill,
            ringBg,
            _textures!.GetRingColor(key),
            _textures!.GetIconTint(key));
    }

    /// <summary>
    /// 复制原版 ToolHudIcon 对象作为视觉模板：保留原生中心贴图层级与圆环层级，
    /// 移除其驱动逻辑后由我们控制贴图/计数/颜色。
    /// </summary>
    private bool TryCreateNativeIcon(string key)
    {
        if (_templateRoot == null || _templateIconPath == null || _templateFillPath == null || _templateBgPath == null)
            return false;

        var cloneGo = UnityEngine.Object.Instantiate(_templateRoot.gameObject, transform);
        cloneGo.name = $"CE_Icon_{key}";

        var hud = cloneGo.GetComponent<ToolHudIcon>();
        if (hud != null)
        {
            hud.enabled = false;
            UnityEngine.Object.Destroy(hud);
        }
        var switchMode = cloneGo.GetComponent<RadialHudSwitchModeSettings>();
        if (switchMode != null)
        {
            switchMode.enabled = false;
            UnityEngine.Object.Destroy(switchMode);
        }
        foreach (var eventRegister in cloneGo.GetComponents<EventRegister>())
            UnityEngine.Object.Destroy(eventRegister);
        foreach (var eventResponder in cloneGo.GetComponents<EventResponder>())
            UnityEngine.Object.Destroy(eventResponder);

        var icon = cloneGo.transform.Find(_templateIconPath)?.GetComponent<SpriteRenderer>();
        var fill = cloneGo.transform.Find(_templateFillPath)?.GetComponent<Image>();
        var bg = cloneGo.transform.Find(_templateBgPath)?.GetComponent<Image>();
        if (icon == null || fill == null || bg == null)
        {
            UnityEngine.Object.Destroy(cloneGo);
            _log?.LogWarning($"[HudStatusIconHost] native icon clone failed for '{key}'; falling back to custom build.");
            return false;
        }

        icon.sprite = _textures!.GetIconSprite(key);
        var nativeIconScale = _textures!.GetIconScale(key);
        icon.transform.localScale = new Vector3(nativeIconScale, nativeIconScale, 1f);
        _icons[key] = new IconView(
            cloneGo,
            icon,
            fill,
            bg,
            _textures!.GetRingColor(key),
            _textures!.GetIconTint(key));
        _log?.LogInfo($"[HudStatusIconHost][probe] native icon cloned for '{key}' from {BuildPath(_templateRoot)}");
        return true;
    }

    private Image CreateRingImage(Transform parent, int layer)
    {
        var ringGo = new GameObject("Ring", typeof(RectTransform), typeof(Image)) { layer = layer };
        ringGo.transform.SetParent(parent, false);
        var rect = ringGo.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(1f, 1f);
        var ring = ringGo.GetComponent<Image>();
        ring.sprite = _nativeRingSprite ?? _textures!.RingSprite;
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.raycastTarget = false;
        return ring;
    }

    private void RebuildLayout()
    {
        if (_icons.Count == 0) return;

        if (_gridManaged)
        {
            _grid?.UpdatePositions();
            LogRowStructureCompact(null);
            return;
        }

        var positions = new List<float>();
        float? referenceY = null;
        if (_rowAnchor != null)
        {
            foreach (Transform child in _rowAnchor)
            {
                if (child == transform || child.IsChildOf(transform)) continue;
                if (!child.gameObject.activeInHierarchy) continue;
                if (child.GetComponent<ToolHudIcon>() == null &&
                    child.GetComponent<Image>() == null &&
                    child.GetComponent<SpriteRenderer>() == null)
                {
                    continue;
                }
                positions.Add(child.localPosition.x);
                if (referenceY == null && child.GetComponent<ToolHudIcon>() != null)
                    referenceY = child.localPosition.y;
            }
        }

        var layout = ToolRowLayoutCalculator.Calculate(
            positions,
            referenceY,
            _config.Spacing,
            _config.FallbackOffset.x);

        var index = 0;
        foreach (var view in _icons.Values)
        {
            view.Root.transform.localPosition = new Vector3(
                layout.StartX + index * layout.Spacing,
                layout.RowY,
                0f);
            index++;
        }

        LogRowStructureCompact(layout);
    }

    private void AttachToRow(Transform anchor)
    {
        _rowAnchor = anchor;
        _grid = anchor.GetComponent<TransformLayoutGrid>();
        _gridManaged = _grid != null;
        if (anchor != transform)
        {
            transform.SetParent(anchor, false);
            transform.localPosition = Vector3.zero;
        }
        _log?.LogInfo($"[HudStatusIconHost][probe] row anchor: {BuildPath(anchor)} gridManaged={_gridManaged}");
        CaptureNativeRing(anchor);
    }

    /// <summary>
    /// 复用原版 ToolHudIcon 的圆环贴图，让状态图标视觉与原版完全一致。
    /// </summary>
    private void CaptureNativeRing(Transform anchor)
    {
        if (anchor == null) return;
        Transform? preferred = null;
        foreach (Transform child in anchor)
        {
            var toolHudIcon = child.GetComponent<ToolHudIcon>();
            if (toolHudIcon == null) continue;
            // 用户指定使用中图标 N 的样式；找不到再退回第一个 ToolHudIcon。
            if (preferred == null || child.name.EndsWith("N", StringComparison.Ordinal))
                preferred = child;
        }
        if (preferred == null) return;

        var preferredHudIcon = preferred.GetComponent<ToolHudIcon>();
        {
            var image = preferred.GetComponentInChildren<Image>();
            if (image != null && image.sprite != null)
            {
                _nativeRingSprite = image.sprite;
                _log?.LogInfo($"[HudStatusIconHost][probe] native ring sprite captured from {BuildPath(preferred)}");
            }

            var iconField = AccessTools.Field(typeof(RadialHudIcon), "icon");
            var fillField = AccessTools.Field(typeof(RadialHudIcon), "radialImage");
            var bgField = AccessTools.Field(typeof(RadialHudIcon), "radialImageBg");
            if (iconField?.GetValue(preferredHudIcon) is SpriteRenderer iconRenderer)
                _templateIconPath = GetRelativePath(preferred, iconRenderer.transform);
            if (fillField?.GetValue(preferredHudIcon) is Image fillImage)
                _templateFillPath = GetRelativePath(preferred, fillImage.transform);
            if (bgField?.GetValue(preferredHudIcon) is Image bgImage)
                _templateBgPath = GetRelativePath(preferred, bgImage.transform);
            if (_templateIconPath != null && _templateFillPath != null && _templateBgPath != null)
                _templateRoot = preferred;

            return;
        }
    }

    private static string? GetRelativePath(Transform root, Transform target)
    {
        if (root == null || target == null) return null;
        var names = new List<string>();
        var current = target;
        while (current != null && current != root)
        {
            names.Add(current.name);
            current = current.parent;
        }
        if (current != root) return null;
        names.Reverse();
        return string.Join("/", names);
    }

    private void LogHierarchy(Transform parent, int depth, int maxDepth)
    {
        if (parent == null || depth > maxDepth) return;
        foreach (Transform child in parent)
        {
            var components = string.Join(",", child.GetComponents<Component>().Select(c => c.GetType().Name));
            _log?.LogInfo($"[HudStatusIconHost][probe] {BuildPath(child)} layer={child.gameObject.layer} [{components}]");
            LogHierarchy(child, depth + 1, maxDepth);
        }
    }

    private void LogSiblingOverview(Transform? parent, string label)
    {
        if (parent == null) return;
        _log?.LogInfo($"[HudStatusIconHost][probe] {label} sibling overview:");
        foreach (Transform child in parent)
        {
            _log?.LogInfo($"[HudStatusIconHost][probe]   {child.name} layer={child.gameObject.layer}");
        }
    }

    private void LogRowStructure(string reason)
    {
        if (_rowAnchor == null || _log == null || !_config.LogHierarchyProbe) return;
        var anchorComponents = string.Join(",", _rowAnchor.GetComponents<Component>().Select(c => c.GetType().Name));
        _log.LogInfo($"[HudStatusIconHost][probe] row structure ({reason}) anchor={BuildPath(_rowAnchor)} [{anchorComponents}]");
        foreach (Transform child in _rowAnchor)
        {
            var components = string.Join(",", child.GetComponents<Component>().Select(c => c.GetType().Name));
            _log.LogInfo(
                $"[HudStatusIconHost][probe]   {child.name} layer={child.gameObject.layer} " +
                $"active={child.gameObject.activeSelf} pos={child.localPosition} scale={child.localScale} [{components}]");
        }

        var parent = _rowAnchor.parent;
        if (parent != null)
        {
            var parentComponents = string.Join(",", parent.GetComponents<Component>().Select(c => c.GetType().Name));
            _log.LogInfo($"[HudStatusIconHost][probe] row parent '{parent.name}' [{parentComponents}] siblings:");
            foreach (Transform sibling in parent)
            {
                var components = string.Join(",", sibling.GetComponents<Component>().Select(c => c.GetType().Name));
                _log.LogInfo($"[HudStatusIconHost][probe]   {sibling.name} layer={sibling.gameObject.layer} [{components}]");
            }
        }
    }

    private void LogRowStructureCompact(ToolRowLayout? layout)
    {
        if (_rowAnchor == null || _log == null || !_config.LogHierarchyProbe) return;
        if (_rowProbeLogged) return; // 只记录一次，避免每次装备变化都把整行刷屏
        _rowProbeLogged = true;
        var children = string.Join(
            "; ",
            _rowAnchor
                .Cast<Transform>()
                .Where(c => c != transform)
                .Select(c => $"{c.name}(active={c.gameObject.activeSelf},x={c.localPosition.x:F2})"));
        var layoutInfo = layout == null
            ? "grid-managed"
            : $"startX={layout.StartX:F2} y={layout.RowY:F2} spacing={layout.Spacing:F2}";
        _log.LogInfo($"[HudStatusIconHost][probe] row relayout {layoutInfo} children=[{children}]");
    }

    private static string BuildPath(Transform transform)
    {
        var names = new List<string>();
        var current = transform;
        while (current != null)
        {
            names.Add(current.name);
            current = current.parent;
        }
        names.Reverse();
        return string.Join("/", names);
    }

    private static Color Dim(Color color, float factor) =>
        new(color.r * factor, color.g * factor, color.b * factor, color.a);

    private sealed class IconView
    {
        private readonly Color _iconTint;
        private Text? _centerLabel;
        private static Font? _centerFont;

        public IconView(
            GameObject root,
            SpriteRenderer icon,
            Image ringFill,
            Image ringBg,
            Color ringColor,
            Color iconTint)
        {
            Root = root;
            Icon = icon;
            RingFill = ringFill;
            RingBg = ringBg;
            RingColor = ringColor;
            _iconTint = iconTint;
        }

        public GameObject Root { get; }
        public SpriteRenderer Icon { get; }
        public Image RingFill { get; }
        public Image RingBg { get; }
        public Color RingColor { get; }

        public void Set(StatusIconState state)
        {
            Root.SetActive(state.Visible);
            if (!state.Visible) return;

            var ratio = state.Max <= 0 ? 1f : Mathf.Clamp01((float)state.Current / state.Max);
            RingFill.fillAmount = ratio;
            RingBg.fillAmount = 1f - ratio;
            var empty = state.Current <= 0;
            Icon.color = empty ? Dim(_iconTint, 0.45f) : _iconTint;
            var ringColor = state.ColorOverride != null &&
                            ColorUtility.TryParseHtmlString(state.ColorOverride, out var overrideColor)
                ? overrideColor
                : RingColor;
            RingFill.color = empty ? Dim(ringColor, 0.45f) : ringColor;
            RingBg.color = Dim(ringColor, 0.30f);

            if (state.CenterText != null)
            {
                var label = EnsureCenterText();
                if (label != null) label.text = state.CenterText;
            }
            else if (_centerLabel != null)
            {
                _centerLabel.gameObject.SetActive(false);
            }
        }

        private Text? EnsureCenterText()
        {
            if (_centerLabel != null)
            {
                _centerLabel.gameObject.SetActive(true);
                return _centerLabel;
            }
            var font = GetCenterFont();
            if (font == null) return null;

            var go = new GameObject("CenterText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text))
            {
                layer = Root.layer,
            };
            go.transform.SetParent(Root.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1.8f, 1.0f);
            rect.localPosition = Vector3.zero;

            var label = go.GetComponent<Text>();
            label.font = font;
            label.fontSize = 42;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            _centerLabel = label;
            return label;
        }

        private static Font? GetCenterFont()
        {
            if (_centerFont != null) return _centerFont;
            try
            {
                _centerFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[HudStatusIconHost] LegacyRuntime.ttf unavailable: {ex.Message}");
            }
            if (_centerFont == null)
            {
                try
                {
                    _centerFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogWarning($"[HudStatusIconHost] Arial.ttf unavailable; center text disabled. {ex.Message}");
                }
            }
            return _centerFont;
        }
    }
}
