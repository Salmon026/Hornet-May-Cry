using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Tools;
using CrestsEvolve.GameInterop;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 储备缚丝 HUD 唯一写者：上限随有效工具等级（1/1、2/2、3/3），环色用默认蓝；
/// 免费缚丝使用后 -1 并请求恢复；白槽击败敌人 +1（不超过当前上限）；坐椅回初始。
/// </summary>
public sealed class ReserveBindHudDriver : IDisposable
{
    public const string ToolName = "Reserve Bind";
    public const string IconOwner = "tool-equip";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly ReserveBindOptions _options;
    private readonly Func<bool> _isEquipped;
    private readonly ToolLevelService _levels;
    private readonly Func<bool> _isInWhiteSlot;
    private readonly ReserveBindState _state = new();
    private bool _started;
    private bool _warnedEquip;
    private bool _warnedWhiteSlot;

    public ReserveBindHudDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        ReserveBindOptions options,
        Func<bool> isEquipped,
        ToolLevelService levels,
        Func<bool> isInWhiteSlot)
    {
        _log = log;
        _events = events;
        _ledger = ledger;
        _options = options;
        _isEquipped = isEquipped;
        _levels = levels;
        _isInWhiteSlot = isInWhiteSlot;
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        _events.ToolEquipsChanged += OnToolEquipsChanged;
        _events.BenchRested += OnBenchRested;
        _events.EnemyKilled += OnEnemyKilled;
        _levels.Changed += OnLevelsChanged;
        OnToolEquipsChanged();
    }

    public bool TryRestore()
    {
        if (!_started) return false;
        var restored = _state.OnFreeBindUsed();
        Write();
        return restored;
    }

    public void Dispose()
    {
        if (!_started) return;
        _started = false;
        _events.ToolEquipsChanged -= OnToolEquipsChanged;
        _events.BenchRested -= OnBenchRested;
        _events.EnemyKilled -= OnEnemyKilled;
        _levels.Changed -= OnLevelsChanged;
        _state.Reset();
        var key = StatusIconDefaults.ToolKey(ToolName);
        _ledger.SetVisible(key, IconOwner, false);
        _ledger.Set(key, IconOwner, 0);
    }

    private void OnToolEquipsChanged()
    {
        if (SafeEquipped())
        {
            _state.SetInitial(SafeLevel());
        }
        else
        {
            _state.Reset();
        }
        Write();
    }

    private void OnBenchRested()
    {
        if (SafeEquipped()) _state.SetInitial(SafeLevel());
        Write();
    }

    private void OnEnemyKilled(EnemyKilledEvent e)
    {
        if (!SafeEquipped()) return;
        if (!SafeWhiteSlot()) return;
        _state.OnEnemyKilledInWhiteSlot();
        Write();
        try
        {
            ReserveBindBridge.TryRepairTool?.Invoke();
        }
        catch (Exception ex)
        {
            if (!_warnedWhiteSlot)
            {
                _warnedWhiteSlot = true;
                _log.LogWarning($"[ReserveBind] white-slot tool repair failed: {ex.Message}");
            }
        }
    }

    private void OnLevelsChanged()
    {
        if (SafeEquipped()) _state.SetInitial(SafeLevel());
        Write();
    }

    private void Write()
    {
        var key = StatusIconDefaults.ToolKey(ToolName);
        var equipped = SafeEquipped();
        var level = Math.Max(1, _state.Level);
        _ledger.SetMax(key, IconOwner, level);
        _ledger.SetVisible(key, IconOwner, equipped);
        _ledger.Set(key, IconOwner, equipped ? _state.Charges : 0);
        _ledger.SetColorOverride(key, IconOwner, null);
    }

    private bool SafeEquipped()
    {
        try
        {
            return _isEquipped();
        }
        catch (Exception ex)
        {
            if (!_warnedEquip)
            {
                _warnedEquip = true;
                _log.LogWarning($"[ReserveBind] equip query failed: {ex.Message}");
            }
            return false;
        }
    }

    private int SafeLevel()
    {
        try
        {
            return Math.Max(1, _levels.EffectiveLevel(ToolName));
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[ReserveBind] level query failed: {ex.Message}");
            return 1;
        }
    }

    private bool SafeWhiteSlot()
    {
        try
        {
            return _isInWhiteSlot();
        }
        catch (Exception ex)
        {
            if (!_warnedWhiteSlot)
            {
                _warnedWhiteSlot = true;
                _log.LogWarning($"[ReserveBind] white-slot query failed: {ex.Message}");
            }
            return false;
        }
    }
}
