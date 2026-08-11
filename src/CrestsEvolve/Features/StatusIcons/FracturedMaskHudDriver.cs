using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Tools;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 碎面甲 HUD 唯一写者：红 6/6；初始充能 = 有效工具等级（1/2/3），坐椅恢复初始；
/// 破碎时充能 >0 则 -1 并请求立即修复；白槽击败敌人 +1（上限 6）。
/// </summary>
public sealed class FracturedMaskHudDriver : IDisposable
{
    public const string ToolName = "Fractured Mask";
    public const string IconOwner = "tool-equip";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly FracturedMaskOptions _options;
    private readonly Func<bool> _isEquipped;
    private readonly ToolLevelService _levels;
    private readonly Func<bool> _isInWhiteSlot;
    private readonly Func<bool>? _superRageActive;
    private readonly Func<int>? _superRageRepairCount;
    private readonly Func<bool>? _tryConsumeSuperRageRepair;
    private readonly FracturedMaskState _state;
    private bool _started;
    private bool _warnedEquip;
    private bool _warnedWhiteSlot;

    public FracturedMaskHudDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        FracturedMaskOptions options,
        Func<bool> isEquipped,
        ToolLevelService levels,
        Func<bool> isInWhiteSlot,
        Func<bool>? superRageActive = null,
        Func<int>? superRageRepairCount = null,
        Func<bool>? tryConsumeSuperRageRepair = null)
    {
        _log = log;
        _events = events;
        _ledger = ledger;
        _options = options;
        _isEquipped = isEquipped;
        _levels = levels;
        _isInWhiteSlot = isInWhiteSlot;
        _superRageActive = superRageActive;
        _superRageRepairCount = superRageRepairCount;
        _tryConsumeSuperRageRepair = tryConsumeSuperRageRepair;
        _state = new FracturedMaskState(options.MaxCharges);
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

    public bool TryRepair()
    {
        if (!_started) return false;
        if (_superRageActive?.Invoke() == true)
        {
            // 野兽亡怒plus：面甲破损优先消耗超级亡怒修复次数池。
            var consumed = _tryConsumeSuperRageRepair?.Invoke() ?? false;
            if (consumed) Write();
            return consumed;
        }
        var repaired = _state.OnBreak();
        Write();
        return repaired;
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
        _ledger.SetColorOverride(key, IconOwner, null);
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
    }

    private void OnLevelsChanged()
    {
        if (SafeEquipped()) _state.SetInitial(SafeLevel());
        Write();
    }

    private void Write()
    {
        var key = StatusIconDefaults.ToolKey(ToolName);
        if (_superRageActive?.Invoke() == true)
        {
            _ledger.SetMax(key, IconOwner, _options.MaxCharges);
            _ledger.SetVisible(key, IconOwner, true);
            _ledger.Set(key, IconOwner, Math.Max(0, _superRageRepairCount?.Invoke() ?? 0));
            _ledger.SetColorOverride(key, IconOwner, StatusIconDefaults.RedColor);
            return;
        }
        var equipped = SafeEquipped();
        _ledger.SetMax(key, IconOwner, _options.MaxCharges);
        _ledger.SetVisible(key, IconOwner, equipped);
        _ledger.Set(key, IconOwner, equipped ? _state.Charges : 0);
        _ledger.SetColorOverride(key, IconOwner, equipped ? StatusIconDefaults.RedColor : null);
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
                _log.LogWarning($"[FracturedMask] equip query failed: {ex.Message}");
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
            _log.LogWarning($"[FracturedMask] level query failed: {ex.Message}");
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
                _log.LogWarning($"[FracturedMask] white-slot query failed: {ex.Message}");
            }
            return false;
        }
    }
}
