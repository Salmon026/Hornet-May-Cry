using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 猎手原版专注状态（HunterUpgCrestStateInfo）读写访问器。
/// `hunterUpgState` 是 HeroController 私有字段（E1 反编译）；
/// 亡怒期间把 CurrentMeterHits 强制到 12 层阈值，退出恢复原值。
/// </summary>
public sealed class HunterStateAccessor
{
    private readonly ManualLogSource _log;
    private readonly FieldInfo? _hunterStateField;
    private int? _savedMeterHits;
    private bool _forceActive;
    private bool _warned;

    public HunterStateAccessor(ManualLogSource log)
    {
        _log = log;
        _hunterStateField = AccessTools.Field(typeof(HeroController), "hunterUpgState");
        if (_hunterStateField == null)
        {
            _log.LogWarning("[HunterState] hunterUpgState field not found; rage focus forcing disabled.");
        }
    }

    public bool IsReady => _hunterStateField != null;

    public void SetFocusActive(bool active, int forcedMeterHits)
    {
        if (_hunterStateField == null || forcedMeterHits <= 0) return;
        var hero = HeroController.instance;
        if (hero == null) return;

        try
        {
            var state = (HeroController.HunterUpgCrestStateInfo)_hunterStateField.GetValue(hero);
            if (active)
            {
                if (!_forceActive)
                {
                    _savedMeterHits = state.CurrentMeterHits;
                    _forceActive = true;
                }
                state.CurrentMeterHits = forcedMeterHits;
            }
            else
            {
                if (!_forceActive) return;
                state.CurrentMeterHits = _savedMeterHits ?? 0;
                _forceActive = false;
                _savedMeterHits = null;
            }
            _hunterStateField.SetValue(hero, state);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log.LogWarning($"[HunterState] access failed ({ex.GetType().Name}: {ex.Message}); suppressing further warnings.");
    }
}
