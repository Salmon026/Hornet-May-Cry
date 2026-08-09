using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using CrestsEvolve.GameInterop.Reflection;
using UnityEngine;

namespace CrestsEvolve.GameInterop.CrestSwitching;

/// <summary>
/// HeroController 状态反射缓存（从原 CrestQuickSwitchIntegration 拆出）。
/// 只在 AttachHero/场景重绑时初始化，不每帧解析。
/// </summary>
public sealed class HeroReflectionCache
{
    private readonly ManualLogSource _log;

    private FieldInfo? _cState;
    private FieldInfo? _attacking;
    private FieldInfo? _upAttacking;
    private FieldInfo? _downAttacking;
    private FieldInfo? _nailCharging;
    private FieldInfo? _dashing;
    private FieldInfo? _backDashing;
    private FieldInfo? _canControl;
    private FieldInfo? _isDashStabBouncing;
    private FieldInfo? _acceptingInput;
    private FieldInfo? _controlRelinquished;
    private MethodInfo? _addInvincibleTime;
    private FieldInfo? _invincibleTimer;
    private MethodInfo? _resetAttacksDash;
    private MethodInfo? _resetAttacks;
    private readonly List<MethodInfo> _dashCancelMethods = new();

    public HeroReflectionCache(ManualLogSource log) => _log = log;

    public void Initialize(HeroController hero)
    {
        Type heroType = hero.GetType();
        _cState = ReflectionLookup.FindField(heroType, "cState", "CState", "heroState");
        Type? stateType = _cState?.FieldType;

        if (stateType != null)
        {
            _attacking = ReflectionLookup.FindField(stateType, "attacking");
            _upAttacking = ReflectionLookup.FindField(stateType, "upAttacking");
            _downAttacking = ReflectionLookup.FindField(stateType, "downAttacking");
            _nailCharging = ReflectionLookup.FindField(stateType, "nailCharging", "chargingAttack");
            _dashing = ReflectionLookup.FindField(stateType, "dashing", "isDashing");
            _backDashing = ReflectionLookup.FindField(stateType, "backDashing", "isBackDashing");
            _canControl = ReflectionLookup.FindField(stateType, "canControl");
        }

        _isDashStabBouncing = ReflectionLookup.FindField(heroType, "isDashStabBouncing");
        _acceptingInput = ReflectionLookup.FindField(heroType, "acceptingInput");
        _controlRelinquished = ReflectionLookup.FindField(heroType, "controlRelinquished");
        _addInvincibleTime = ReflectionLookup.FindMethod(heroType, "AddInvincibleTime", typeof(float));
        _invincibleTimer = ReflectionLookup.FindField(heroType, "invincibleTimer");
        _resetAttacksDash = ReflectionLookup.FindMethod(heroType, "ResetAttacksDash");
        _resetAttacks = ReflectionLookup.FindMethod(heroType, "ResetAttacks", typeof(bool));

        _dashCancelMethods.Clear();
        foreach (string name in new[] { "CancelDash", "StopDash", "EndDash", "DashEnd", "ResetDash" })
        {
            MethodInfo? method = ReflectionLookup.FindMethod(heroType, name);
            if (method != null && !_dashCancelMethods.Contains(method)) _dashCancelMethods.Add(method);
        }
    }

    public bool IsAttackOrChargeActive(HeroController hero)
    {
        object? state = _cState?.GetValue(hero);
        return state != null &&
               (ReadBool(state, _attacking) ||
                ReadBool(state, _upAttacking) ||
                ReadBool(state, _downAttacking) ||
                ReadBool(state, _nailCharging));
    }

    public bool IsDashLikeActive(HeroController hero)
    {
        object? state = _cState?.GetValue(hero);
        return (state != null && (ReadBool(state, _dashing) || ReadBool(state, _backDashing))) ||
               ReadBool(hero, _isDashStabBouncing);
    }

    public bool HasControl(HeroController hero)
    {
        try
        {
            object? state = _cState?.GetValue(hero);
            bool canControl = true;
            if (state != null && _canControl != null) canControl &= ReadBool(state, _canControl);
            if (_acceptingInput != null) canControl &= ReadBool(hero, _acceptingInput);
            if (_controlRelinquished != null) canControl &= !ReadBool(hero, _controlRelinquished);
            return canControl;
        }
        catch { return false; }
    }

    public void NormalizeDashExit(HeroController hero, bool zeroHorizontalVelocity)
    {
        try { _resetAttacksDash?.Invoke(hero, null); } catch { }
        try { _resetAttacks?.Invoke(hero, new object[] { true }); } catch { }

        foreach (MethodInfo method in _dashCancelMethods)
        {
            try { method.Invoke(hero, null); } catch { }
        }

        object? state = null;
        try { state = _cState?.GetValue(hero); } catch { }
        if (state != null)
        {
            WriteBool(state, _dashing, false);
            WriteBool(state, _backDashing, false);
        }
        WriteBool(hero, _isDashStabBouncing, false);

        if (zeroHorizontalVelocity) ZeroHorizontalVelocity(hero);
    }

    public void ApplyInvincibility(HeroController hero, float seconds)
    {
        if (seconds <= 0f) return;
        try
        {
            if (_addInvincibleTime != null)
            {
                _addInvincibleTime.Invoke(hero, new object[] { seconds });
                return;
            }

            if (_invincibleTimer != null)
            {
                float current = Convert.ToSingle(_invincibleTimer.GetValue(hero));
                _invincibleTimer.SetValue(hero, Mathf.Max(current, seconds));
            }
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[CrestQuickSwitch] Failed to apply invulnerability: {ex.Message}");
        }
    }

    private static void ZeroHorizontalVelocity(HeroController hero)
    {
        try
        {
            Rigidbody2D? body = hero.GetComponent<Rigidbody2D>();
            if (body == null) return;

            Type bodyType = body.GetType();
            PropertyInfo? velocityProperty =
                HarmonyLib.AccessTools.Property(bodyType, "linearVelocity") ??
                HarmonyLib.AccessTools.Property(bodyType, "velocity");

            if (velocityProperty != null && velocityProperty.CanRead && velocityProperty.CanWrite)
            {
                object? value = velocityProperty.GetValue(body, null);
                if (value is Vector2 velocity)
                    velocityProperty.SetValue(body, new Vector2(0f, velocity.y), null);
            }
        }
        catch { }
    }

    private static bool ReadBool(object target, FieldInfo? field)
    {
        try { return field != null && field.GetValue(target) is bool value && value; }
        catch { return false; }
    }

    private static void WriteBool(object target, FieldInfo? field, bool value)
    {
        try
        {
            if (field != null && field.FieldType == typeof(bool)) field.SetValue(target, value);
        }
        catch { }
    }
}
