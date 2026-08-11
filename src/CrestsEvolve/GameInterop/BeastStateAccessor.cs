using System;
using System.Reflection;
using BepInEx.Logging;
using GlobalSettings;
using HarmonyLib;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// WarriorState 只读/写访问器：warriorState 是 HeroController 私有字段（E1 反编译），
/// 读取/写回走缓存的 FieldInfo，避免每帧反射解析。
/// </summary>
public sealed class BeastStateAccessor
{
    private readonly ManualLogSource _log;
    private readonly FieldInfo? _warriorStateField;
    private bool _warned;

    public BeastStateAccessor(ManualLogSource log)
    {
        _log = log;
        _warriorStateField = AccessTools.Field(typeof(HeroController), "warriorState");
        if (_warriorStateField == null)
        {
            _log.LogWarning("[BeastState] warriorState field not found; kill duration extension disabled.");
        }
    }

    public void AddRageTime(float seconds, float max)
    {
        if (_warriorStateField == null || seconds <= 0) return;
        try
        {
            var hero = HeroController.instance;
            if (hero == null) return;
            var state = (HeroController.WarriorCrestStateInfo)_warriorStateField.GetValue(hero);
            if (!state.IsInRageMode) return;
            state.RageEffectTimeLeft = Math.Min(max, state.RageEffectTimeLeft + seconds);
            _warriorStateField.SetValue(hero, state);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public bool IsInRageMode()
    {
        if (_warriorStateField == null) return false;
        var hero = HeroController.instance;
        if (hero == null) return false;
        try
        {
            var state = (HeroController.WarriorCrestStateInfo)_warriorStateField.GetValue(hero);
            return state.IsInRageMode;
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return false;
        }
    }

    /// <summary>亡怒期间直接激活原版狂暴（不走 Bind FSM 特效/闪动），并设置原版时长。</summary>
    public void SetRageStateActive(bool active)
    {
        if (!active || _warriorStateField == null) return;
        var hero = HeroController.instance;
        if (hero == null) return;
        try
        {
            var state = (HeroController.WarriorCrestStateInfo)_warriorStateField.GetValue(hero);
            state.IsInRageMode = true;
            state.RageEffectTimeLeft = Gameplay.WarriorRageDuration;
            state.RageHealTimeLeft = Gameplay.WarriorRageDuration + Gameplay.WarriorRageGraceTime;
            _warriorStateField.SetValue(hero, state);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    /// <summary>
    /// 锁住狂暴命中回血：把 RageModeHealCount 推到配额上限，使 NailHitEnemy 的回血分支不触发。
    /// 玩家按治疗走原版 Bind 时 BindCompleted 会复位整个 warriorState，从而自然解锁。
    /// </summary>
    public void SetRageHealBlocked(bool blocked)
    {
        if (!blocked || _warriorStateField == null) return;
        var hero = HeroController.instance;
        if (hero == null) return;
        try
        {
            var state = (HeroController.WarriorCrestStateInfo)_warriorStateField.GetValue(hero);
            state.RageModeHealCount = hero.GetRageModeHealCap();
            _warriorStateField.SetValue(hero, state);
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
        _log.LogWarning($"[BeastState] access failed ({ex.GetType().Name}: {ex.Message}); suppressing further warnings.");
    }
}
