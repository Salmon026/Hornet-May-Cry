using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 诊断探针（不改行为）：角色“能移动但不能转身”时输出精确现场。
/// HeroController.CanTurn = !downSpikeBouncing && !queuedAutoThrowTool && !animCtrl.IsTurnBlocked()；
/// 本探针在 TrySetCorrectFacing 返回 false 且横向输入非零时（每 5 秒限频一次）
/// 记录三个条件、isToolThrowing、willThrowTool、当前动画 clip 与 Spell Control FSM 活动状态，
/// 用于确定到底是哪条路径把转身锁住。
/// </summary>
public static class TurnBlockedProbePatch
{
    private static ManualLogSource? _log;
    private static FieldInfo? _moveInput;
    private static FieldInfo? _queuedAutoThrowTool;
    private static FieldInfo? _cState;
    private static FieldInfo? _downSpikeBouncing;
    private static FieldInfo? _willThrowTool;
    private static FieldInfo? _isToolThrowing;
    private static FieldInfo? _animatorField;
    private static float _lastLogTime = float.MinValue;

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _moveInput = AccessTools.Field(typeof(HeroController), "move_input");
        _queuedAutoThrowTool = AccessTools.Field(typeof(HeroController), "queuedAutoThrowTool");
        _cState = AccessTools.Field(typeof(HeroController), "cState");
        _downSpikeBouncing = _cState == null ? null : AccessTools.Field(_cState.FieldType, "downSpikeBouncing");
        _willThrowTool = AccessTools.Field(typeof(HeroController), "willThrowTool");
        _isToolThrowing = _cState == null ? null : AccessTools.Field(_cState.FieldType, "isToolThrowing");
        var animCtrlType = typeof(HeroAnimationController);
        _animatorField = animCtrlType == null ? null : AccessTools.Field(animCtrlType, "animator");
    }

    public static void TrySetCorrectFacingPostfix(HeroController __instance, bool __result)
    {
        if (__result || __instance == null || Time.unscaledTime - _lastLogTime < 5f) return;
        try
        {
            var move = (float)(_moveInput?.GetValue(__instance) ?? 0f);
            if (Mathf.Abs(move) < 0.01f) return;
            _lastLogTime = Time.unscaledTime;

            var cState = _cState?.GetValue(__instance);
            var queued = (bool)(_queuedAutoThrowTool?.GetValue(__instance) ?? false);
            var downSpike = cState != null
                && _downSpikeBouncing != null
                && (bool)(_downSpikeBouncing.GetValue(cState) ?? false);
            var isToolThrowing = cState != null
                && _isToolThrowing != null
                && (bool)(_isToolThrowing.GetValue(cState) ?? false);
            var clip = "<unknown>";
            try
            {
                var animator = _animatorField?.GetValue(__instance.AnimCtrl);
                if (animator != null)
                {
                    var current = animator.GetType().GetProperty("CurrentClip")?.GetValue(animator);
                    clip = current?.GetType().GetProperty("name")?.GetValue(current)?.ToString() ?? "<null>";
                }
            }
            catch
            {
                // 取不到动画 clip 不阻塞探针主输出。
            }

            var spellControl = "<not-found>";
            foreach (var fsm in __instance.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName == "Spell Control")
                {
                    spellControl = fsm.ActiveStateName;
                    break;
                }
            }

            _log?.LogWarning(
                $"[TurnBlockedProbe] move={move:F2} canTurn=false " +
                $"queuedAutoThrowTool={queued} downSpikeBouncing={downSpike} isToolThrowing={isToolThrowing} " +
                $"willThrowTool={_willThrowTool?.GetValue(__instance)} clip={clip} spellControl={spellControl}");
        }
        catch (Exception ex)
        {
            if (Time.unscaledTime - _lastLogTime >= 5f)
            {
                _lastLogTime = Time.unscaledTime;
                _log?.LogWarning($"[TurnBlockedProbe] probe failed: {ex.Message}");
            }
        }
    }
}
