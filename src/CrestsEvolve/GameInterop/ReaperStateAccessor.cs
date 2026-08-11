using System;
using System.Reflection;
using BepInEx.Logging;
using GlobalSettings;
using CrestsEvolve.GameInterop.Binding;
using HarmonyLib;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// HeroController.ReaperState 只读访问器：先经绑定解析 get_ReaperState（E1 反编译），
/// 再反射缓存 IsInReaperMode / ReaperModeDurationLeft；任一层缺失即整体禁用，
/// 只禁用强攻图标相关功能，不影响游戏启动。
/// </summary>
public sealed class ReaperStateAccessor
{
    private readonly ManualLogSource _log;
    private readonly MethodInfo? _stateGetter;
    private readonly PropertyInfo? _modeProperty;
    private readonly FieldInfo? _modeField;
    private readonly PropertyInfo? _durationProperty;
    private readonly FieldInfo? _durationField;
    private readonly FieldInfo? _stateField;
    private bool _rageForced;
    private bool _disabled;
    private bool _warned;
    private float _extraDuration;

    public ReaperStateAccessor(ManualLogSource log, DynamicPatchResolver resolver)
    {
        _log = log;
        _stateGetter = resolver.Resolve("player.reaper.state.mode") as MethodInfo;
        _stateField = AccessTools.Field(typeof(HeroController), "reaperState");
        if (_stateGetter == null)
        {
            _disabled = true;
            _log.LogWarning("[ReaperState] binding 'player.reaper.state.mode' unresolved; strong icon disabled.");
            return;
        }

        var stateType = _stateGetter.ReturnType;
        _modeProperty = AccessTools.Property(stateType, "IsInReaperMode");
        _modeField = _modeProperty == null ? AccessTools.Field(stateType, "IsInReaperMode") : null;
        _durationProperty = AccessTools.Property(stateType, "ReaperModeDurationLeft");
        _durationField = _durationProperty == null ? AccessTools.Field(stateType, "ReaperModeDurationLeft") : null;
        if (_modeProperty == null && _modeField == null)
        {
            _disabled = true;
            _log.LogWarning($"[ReaperState] member 'IsInReaperMode' not found on {stateType.FullName}; strong icon disabled.");
        }
        else if (_durationProperty == null && _durationField == null)
        {
            _disabled = true;
            _log.LogWarning($"[ReaperState] member 'ReaperModeDurationLeft' not found on {stateType.FullName}; countdown disabled.");
        }
        else
        {
            _disabled = false;
            _log.LogInfo($"[ReaperState] accessor ready: {stateType.FullName}.");
        }
    }

    public bool IsInReaperMode()
    {
        if (_disabled || _stateGetter == null) return false;
        var state = GetState();
        if (state == null) return false;
        try
        {
            return Convert.ToBoolean(GetValue(_modeProperty, _modeField, state));
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return false;
        }
    }

    public float SecondsLeft()
    {
        if (_disabled || _stateGetter == null) return 0f;
        var state = GetState();
        if (state == null) return 0f;
        try
        {
            return Convert.ToSingle(GetValue(_durationProperty, _durationField, state));
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return 0f;
        }
    }

    /// <summary>强攻叠加：在原版 Reaper 强化剩余时间上追加秒数，并记录到本 Mod 的额外时长。</summary>
    public void AddReaperModeDuration(float seconds)
    {
        if (_disabled || seconds <= 0f) return;
        _extraDuration += seconds;
        WriteState(state =>
        {
            if (!state.IsInReaperMode) return;
            state.ReaperModeDurationLeft = Math.Max(0f, state.ReaperModeDurationLeft) + seconds;
        });
        _log.LogDebug($"[ReaperState] extra duration += {seconds} (total extra {_extraDuration}).");
    }

    /// <summary>强攻结束/生命周期重置时清空叠加时长。</summary>
    public void ResetExtraDuration()
    {
        if (_extraDuration == 0f) return;
        _extraDuration = 0f;
        _log.LogDebug("[ReaperState] extra duration reset.");
    }

    /// <summary>亡怒期间强制原版收割者强化：IsInReaperMode=true 且剩余时间刷新为原版时长。</summary>
    public void SetRageModeActive(bool active)
    {
        if (active)
        {
            _rageForced = true;
            WriteState(state =>
            {
                state.IsInReaperMode = true;
                state.ReaperModeDurationLeft = Gameplay.ReaperModeDuration + _extraDuration;
            });
        }
        else
        {
            _rageForced = false;
        }
    }

    /// <summary>亡怒期间每帧刷新剩余时间，避免原版强化自然到期。</summary>
    public void RefreshRageDuration()
    {
        if (!_rageForced) return;
        WriteState(state => state.ReaperModeDurationLeft = Gameplay.ReaperModeDuration + _extraDuration);
    }

    private void WriteState(Action<HeroController.ReaperCrestStateInfo> change)
    {
        if (_stateField == null) return;
        var hero = HeroController.instance;
        if (hero == null) return;
        try
        {
            var state = (HeroController.ReaperCrestStateInfo)_stateField.GetValue(hero);
            change(state);
            _stateField.SetValue(hero, state);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private object? GetState()
    {
        try
        {
            var hero = HeroController.instance;
            if (hero == null) return null;
            return _stateGetter!.Invoke(hero, null);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return null;
        }
    }

    private static object? GetValue(PropertyInfo? property, FieldInfo? field, object instance) =>
        property != null ? property.GetValue(instance, null) : field!.GetValue(instance);

    private void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log.LogWarning($"[ReaperState] access failed ({ex.GetType().Name}: {ex.Message}); suppressing further warnings.");
    }
}
