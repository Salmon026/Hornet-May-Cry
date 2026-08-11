using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;

namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 白色工具等级投影：国王之魂/虚空之心 → 蓝色工具 +1；编织者之歌/蜂巢之血 → 黄色工具 +1。
/// 同色工具可叠加（蓝/黄各最多 +2），有效等级仍由 ToolLevelService 统一 0~3 钳制。
/// </summary>
public sealed class WhiteCharmLevelDriver : IDisposable
{
    public const string OffsetSource = "white-charm";
    public const string KingsoulOffsetSource = "white-charm-kingsoul";
    public const string WeaversongOffsetSource = "white-charm-weaversong";
    public const string VoidHeartOffsetSource = "white-charm-void-heart";
    public const string HivebloodOffsetSource = "white-charm-hiveblood";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly ToolLevelService _levels;
    private readonly Func<string, bool> _isEquipped;
    private bool _started;
    private bool _warned;

    public WhiteCharmLevelDriver(
        ManualLogSource log,
        GameEventHub events,
        ToolLevelService levels,
        Func<string, bool> isEquipped)
    {
        _log = log;
        _events = events;
        _levels = levels;
        _isEquipped = isEquipped;
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        _events.ToolEquipsChanged += Refresh;
        _events.SceneChanged += OnSceneChanged;
        _events.CrestChanged += OnCrestChanged;
        Refresh();
    }

    public void Dispose()
    {
        _started = false;
        _events.ToolEquipsChanged -= Refresh;
        _events.SceneChanged -= OnSceneChanged;
        _events.CrestChanged -= OnCrestChanged;
        _levels.ClearToolOffsets(KingsoulOffsetSource);
        _levels.ClearToolOffsets(WeaversongOffsetSource);
        _levels.ClearToolOffsets(VoidHeartOffsetSource);
        _levels.ClearToolOffsets(HivebloodOffsetSource);
    }

    private void OnSceneChanged(string scene) => Refresh();

    private void OnCrestChanged(CrestChangedEvent e) => Refresh();

    private void Refresh()
    {
        var kingsoul = SafeEquipped("Kingsoul");
        var weaversong = SafeEquipped("Weaversong");
        var voidHeart = SafeEquipped("Void Heart");
        var hiveblood = SafeEquipped("Hiveblood");
        _levels.ClearToolOffsets(KingsoulOffsetSource);
        _levels.ClearToolOffsets(WeaversongOffsetSource);
        _levels.ClearToolOffsets(VoidHeartOffsetSource);
        _levels.ClearToolOffsets(HivebloodOffsetSource);

        if (kingsoul)
        {
            foreach (var tool in BlueTools.All)
            {
                _levels.SetOffsetForTool(KingsoulOffsetSource, tool.Name, 1);
            }
        }

        if (voidHeart)
        {
            foreach (var tool in BlueTools.All)
            {
                _levels.SetOffsetForTool(VoidHeartOffsetSource, tool.Name, 1);
            }
        }

        if (weaversong)
        {
            foreach (var tool in YellowTools.All)
            {
                _levels.SetOffsetForTool(WeaversongOffsetSource, tool.Name, 1);
            }
        }

        if (hiveblood)
        {
            foreach (var tool in YellowTools.All)
            {
                _levels.SetOffsetForTool(HivebloodOffsetSource, tool.Name, 1);
            }
        }

        _log.LogDebug(
            $"[WhiteCharmLevel] kingsoul={kingsoul}, voidHeart={voidHeart} (blue +1 each), " +
            $"weaversong={weaversong}, hiveblood={hiveblood} (yellow +1 each).");
    }

    private bool SafeEquipped(string name)
    {
        try
        {
            return _isEquipped(name);
        }
        catch (Exception ex)
        {
            if (!_warned)
            {
                _warned = true;
                _log.LogWarning($"[WhiteCharmLevel] equip query failed ({name}): {ex.Message}");
            }
            return false;
        }
    }
}
