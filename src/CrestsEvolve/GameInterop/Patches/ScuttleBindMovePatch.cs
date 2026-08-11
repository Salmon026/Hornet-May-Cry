using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 迅捷脊锁白槽“可以在治疗时移动”：运行时编辑 `Hero_Hornet | Spell Control`（Bind FSM）的
/// `Take Control` 状态，白槽佩戴 Scuttlebrace 时禁用 `SendMessage RelinquishControlNotVelocity()`，
/// 使 Bind 期间不放弃控制（E1 FSM dump：Take Control 状态包含该 SendMessage）。
/// 保存原 enabled，白槽关闭/卸载恢复。
/// </summary>
public static class ScuttleBindMovePatch
{
    public static Func<string, bool>? IsEquippedInWhiteSlot;

    private static ManualLogSource? _log;
    private static bool _warned;
    private static readonly List<PlayMakerFSM> _patched = new();
    private static readonly ConditionalWeakTable<SendMessage, ActionCache> _cache = new();

    private sealed class ActionCache
    {
        public bool Stored;
        public bool OriginalEnabled;
    }

    private sealed class ScuttleBindMarker : MonoBehaviour
    {
    }

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _warned = false;
    }

    public static void OnFsmStart(PlayMakerFSM __instance)
    {
        if (__instance == null || __instance.Fsm == null) return;
        if (__instance.FsmName != "Spell Control") return;
        if (__instance.gameObject == null
            || !__instance.gameObject.name.StartsWith("Hero_Hornet", StringComparison.Ordinal))
        {
            return;
        }
        if (__instance.GetComponent<ScuttleBindMarker>() != null)
        {
            ApplyValues(__instance);
            return;
        }
        if (!HasRelinquishAction(__instance))
        {
            return;
        }
        __instance.gameObject.AddComponent<ScuttleBindMarker>();
        _patched.Add(__instance);
        ApplyValues(__instance);
        _log?.LogInfo("[Scuttlebrace] Bind FSM hook installed (Take Control move-while-bind).");
    }

    public static void RefreshAll()
    {
        for (var i = _patched.Count - 1; i >= 0; i--)
        {
            var fsm = _patched[i];
            if (fsm == null)
            {
                _patched.RemoveAt(i);
                continue;
            }
            ApplyValues(fsm);
        }
    }

    public static void RestoreAll()
    {
        foreach (var fsm in _patched)
        {
            if (fsm == null) continue;
            ApplyValues(fsm, forceInactive: true);
        }
        _patched.Clear();
    }

    private static bool HasRelinquishAction(PlayMakerFSM fsm)
    {
        foreach (var state in fsm.FsmStates)
        {
            if (state.Name != "Take Control") continue;
            foreach (var action in state.Actions)
            {
                if (action is SendMessage sm
                    && sm.functionCall != null
                    && sm.functionCall.FunctionName == "RelinquishControlNotVelocity")
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static void ApplyValues(PlayMakerFSM fsm, bool forceInactive = false)
    {
        try
        {
            var white = !forceInactive && IsEquippedInWhiteSlot != null && IsEquippedInWhiteSlot("Scuttlebrace");
            foreach (var state in fsm.FsmStates)
            {
                if (state.Name != "Take Control") continue;
                foreach (var action in state.Actions)
                {
                    if (action is not SendMessage sm) continue;
                    if (sm.functionCall == null || sm.functionCall.FunctionName != "RelinquishControlNotVelocity") continue;
                    var cache = _cache.GetOrCreateValue(sm);
                    if (!cache.Stored)
                    {
                        cache.Stored = true;
                        cache.OriginalEnabled = sm.Enabled;
                    }
                    sm.Enabled = white ? false : cache.OriginalEnabled;
                }
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[Scuttlebrace] FSM hook disabled: {ex.GetType().Name}: {ex.Message}");
    }
}
