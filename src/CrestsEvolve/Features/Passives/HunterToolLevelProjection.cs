using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.Features.Rage;
using CrestsEvolve.Features.Tools;
using CrestsEvolve.GameInterop;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 征服者满层奖励 + 亡怒投影：
/// - 猎手门控开启且连击 ≥12 层时，全部蓝黄工具临时 +1 级（ToolLevelService 来源偏移，可与国王之魂/编织者之歌叠加）；
/// - 亡怒/超级亡怒期间仍保留“最低 6 层 + 护符临时 +1 级”投影（HUN-021/023）。
/// 不再做 6/12 层的护符等级投影。
/// </summary>
public sealed class HunterToolLevelProjection : IDisposable
{
    public const string ToolOffsetSource = "hunter-conqueror";

    private readonly ManualLogSource _log;
    private readonly IGameApi _game;
    private readonly HunterPassive _hunter;
    private readonly ToolLevelService _toolLevels;
    private readonly HunterBalanceOptions _balance;
    private readonly RageFeature? _rage;
    private readonly HunterStateAccessor? _hunterState;
    private readonly int _forcedFocusMeterHits;
    private bool _started;
    private bool _active;

    public HunterToolLevelProjection(
        ManualLogSource log,
        IGameApi game,
        HunterPassive hunter,
        ToolLevelService toolLevels,
        HunterBalanceOptions balance,
        RageFeature? rage = null,
        HunterStateAccessor? hunterState = null,
        int forcedFocusMeterHits = 12)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _game = game ?? throw new ArgumentNullException(nameof(game));
        _hunter = hunter ?? throw new ArgumentNullException(nameof(hunter));
        _toolLevels = toolLevels ?? throw new ArgumentNullException(nameof(toolLevels));
        _balance = balance ?? throw new ArgumentNullException(nameof(balance));
        _rage = rage;
        _hunterState = hunterState;
        _forcedFocusMeterHits = Math.Max(1, forcedFocusMeterHits);
        _hunter.Combo.LayerCountChanged += OnComboLayersChanged;
        if (_rage != null) _rage.Changed += OnRageChanged;
        _hunter.Gate.ActiveChanged += OnGateChanged;
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        OnGateChanged(_hunter.Gate.IsActive);
    }

    public void Dispose()
    {
        if (!_started) return;
        _started = false;
        _hunter.Combo.LayerCountChanged -= OnComboLayersChanged;
        if (_rage != null) _rage.Changed -= OnRageChanged;
        _hunter.Gate.ActiveChanged -= OnGateChanged;
        _toolLevels.ClearOffset(ToolOffsetSource);
        _game.SetTemporaryCharmLevelOffset(0, "hunter-tool-projection-dispose");
        _hunterState?.SetFocusActive(false, 0);
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active)
        {
            _toolLevels.ClearOffset(ToolOffsetSource);
            _game.SetTemporaryCharmLevelOffset(0, "hunter-gate-closed");
            return;
        }
        ApplyRageProjection();
        ApplyToolOffset();
    }

    private void OnRageChanged(RageSnapshot snapshot)
    {
        if (!_active || !_balance.Enabled) return;
        ApplyRageProjection();
        ApplyToolOffset();
    }

    private void OnComboLayersChanged(int layers) => ApplyToolOffset();

    private void ApplyRageProjection()
    {
        var mode = _rage?.CurrentMode ?? RageMode.None;
        if (mode == RageMode.Rage || mode == RageMode.SuperRage)
        {
            // HUN-021：亡怒最低 6 层、护符投影 +1 级；HUN-023：超级亡怒继承。
            // 普通亡怒第一阶段：强制原版专注到 12 层（CurrentMeterHits）。
            _hunter.Combo.ForceMinimum(_balance.RageMinStacks);
            _game.SetTemporaryCharmLevelOffset(_balance.Level2CharmOffset, "HUN-021");
            _hunterState?.SetFocusActive(true, _forcedFocusMeterHits);
            _log.LogDebug($"[HunterToolLevel] rage projection active ({mode}).");
            return;
        }

        _hunter.Combo.ForceMinimum(0);
        _game.SetTemporaryCharmLevelOffset(0, "hunter-rage-exit");
        _hunterState?.SetFocusActive(false, 0);
    }

    private void ApplyToolOffset()
    {
        if (!_active || !_balance.Enabled)
        {
            _toolLevels.ClearOffset(ToolOffsetSource);
            return;
        }

        if (_hunter.Combo.LayerCount >= _balance.Level3Threshold)
        {
            _toolLevels.SetOffset(ToolOffsetSource, 1);
        }
        else
        {
            _toolLevels.ClearOffset(ToolOffsetSource);
        }
    }
}
