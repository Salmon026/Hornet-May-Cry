using System;
using System.Collections.Generic;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Tools;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 黄/蓝工具图标驱动：佩戴对应工具时显示图标并置数量 1（满值 3），卸下/换纹章时隐藏。
/// </summary>
public sealed class ToolEquipIconDriver : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly Func<string, bool> _isEquipped;
    private readonly Func<string, bool> _isEquippedInWhiteSlot;
    private readonly ToolLevelService _levels;
    private readonly ToolExclusiveCrests _exclusive;
    private readonly Func<string> _currentCrestId;
    private readonly IReadOnlyList<StatusIconDefaults.ToolIconDefault> _tools;
    private string _currentCrest = "";
    private bool _warnedNotReady;

    public ToolEquipIconDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        Func<string, bool> isEquipped,
        Func<string, bool>? isEquippedInWhiteSlot,
        ToolLevelService levels,
        ToolExclusiveCrests exclusive,
        Func<string> currentCrestId)
    {
        _log = log;
        _events = events;
        _ledger = ledger;
        _isEquipped = isEquipped;
        _isEquippedInWhiteSlot = isEquippedInWhiteSlot ?? (_ => false);
        _levels = levels;
        _exclusive = exclusive;
        _currentCrestId = currentCrestId;
        _tools = StatusIconDefaults.ToolIcons;
    }

    public void Start()
    {
        _events.ToolEquipsChanged += Refresh;
        _events.CrestChanged += OnCrestChanged;
        _levels.Changed += Refresh;
        _currentCrest = _currentCrestId();
        Refresh();
    }

    public void Dispose()
    {
        _events.ToolEquipsChanged -= Refresh;
        _events.CrestChanged -= OnCrestChanged;
        _levels.Changed -= Refresh;
    }

    private void OnCrestChanged(CrestChangedEvent e)
    {
        _currentCrest = e.Current;
        Refresh();
    }

    public void Refresh()
    {
        foreach (var tool in _tools)
        {
            if (tool.ToolName == DiceToolState.ToolName) continue;
            if (tool.ToolName == FracturedMaskHudDriver.ToolName) continue;
            if (tool.ToolName == ReserveBindHudDriver.ToolName) continue;

            var equipped = false;
            try
            {
                equipped = _isEquipped(tool.ToolName);
            }
            catch (Exception ex)
            {
                if (!_warnedNotReady)
                {
                    _warnedNotReady = true;
                    _log.LogWarning($"[ToolEquipIconDriver] tool manager not ready yet; retrying on next equip event. {ex.Message}");
                }
                return;
            }

            var key = StatusIconDefaults.ToolKey(tool.ToolName);
            // 只有蓝/黄（3/3）工具吃临时等级投影；白工具（1/1）保持自身等级。
            var isWhite = WhiteTools.IsWhiteTool(tool.ToolName);
            var inWhiteSlot = false;
            try
            {
                inWhiteSlot = _isEquippedInWhiteSlot(tool.ToolName);
            }
            catch (Exception ex)
            {
                if (!_warnedNotReady)
                {
                    _warnedNotReady = true;
                    _log.LogWarning($"[ToolEquipIconDriver] white-slot query failed for {tool.ToolName}: {ex.Message}");
                }
            }
            var level = isWhite ? _levels.GetLevel(tool.ToolName) : _levels.EffectiveLevel(tool.ToolName);
            var exclusive = _exclusive.IsExclusiveActive(tool.ToolName, _currentCrest);
            // 白工具常显 1/1；蓝/黄在有效等级 >= 2（含投影）、专属变白、或已装入白槽时显示；骰子由 DiceToolState 单独管理。
            var show = equipped && (isWhite || inWhiteSlot || level >= 2 || exclusive);
            _ledger.SetVisible(key, "tool-equip", show);
            _ledger.Set(key, "tool-equip", show ? Math.Max(1, level) : 0);
            _ledger.SetColorOverride(
                key,
                "tool-equip",
                show && (exclusive || inWhiteSlot)
                    ? ToolCatalog.WhiteColor
                    : null);
        }
    }
}
