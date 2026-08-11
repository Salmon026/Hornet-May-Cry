using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using UnityEngine;

namespace CrestsEvolve.GameInterop.BossSkills;

/// <summary>
/// PlayMakerFSM 运行时访问封装（API 经 ilspycmd 反编译 PlayMaker.dll 确认）。
/// 封装：按 Fsm.Name 定位、读当前状态/变量、切状态、发事件。
/// 全部返回可空，未命中不抛异常 —— 供技能运行时与调试探针共用。
/// </summary>
public static class BossFsmAccess
{
    /// <summary>取 GameObject 上指定名字的 FSM（同对象可挂多个 FSM，按 Fsm.Name 区分）。</summary>
    public static PlayMakerFSM? Find(GameObject go, string fsmName)
    {
        if (go == null) return null;
        foreach (var f in go.GetComponents<PlayMakerFSM>())
        {
            if (f != null && f.Fsm != null && f.Fsm.Name == fsmName)
                return f;
        }
        return null;
    }

    /// <summary>全场景找第一个指定名字的 FSM（boss 场景专用，开销大，勿每帧调用）。</summary>
    public static PlayMakerFSM? FindInScene(string fsmName)
    {
        foreach (var f in UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>())
        {
            if (f != null && f.Fsm != null && f.Fsm.Name == fsmName)
                return f;
        }
        return null;
    }

    /// <summary>当前激活状态名。</summary>
    public static string? ActiveState(PlayMakerFSM fsm)
        => fsm?.Fsm?.ActiveStateName;

    /// <summary>状态是否存在。</summary>
    public static bool HasState(PlayMakerFSM fsm, string stateName)
        => fsm?.Fsm?.GetState(stateName) != null;

    /// <summary>切状态（等价 boss FSM 的 SetState）。</summary>
    public static bool SetState(PlayMakerFSM fsm, string stateName)
    {
        if (fsm?.Fsm == null || !HasState(fsm, stateName)) return false;
        fsm.Fsm.SetState(stateName);
        return true;
    }

    /// <summary>给指定对象的指定 FSM 发事件（跨对象，等价 Fsm.SendEventToFsmOnGameObject）。</summary>
    public static bool SendEvent(GameObject go, string fsmName, string eventName)
    {
        var fsm = Find(go, fsmName);
        if (fsm?.Fsm == null) return false;
        fsm.Fsm.SendEventToFsmOnGameObject(go, fsmName, eventName);
        return true;
    }

    /// <summary>向自己 FSM 发事件。</summary>
    public static bool SendEvent(PlayMakerFSM fsm, string eventName)
    {
        if (fsm?.Fsm == null) return false;
        fsm.Fsm.SendEventToFsmOnGameObject(fsm.gameObject, fsm.Fsm.Name, eventName);
        return true;
    }

    /// <summary>读 FsmFloat 变量。</summary>
    public static float? GetFloat(PlayMakerFSM fsm, string varName)
    {
        var v = fsm?.Fsm?.Variables?.GetFsmFloat(varName);
        return v == null ? null : v.Value;
    }

    /// <summary>读 FsmInt 变量。</summary>
    public static int? GetInt(PlayMakerFSM fsm, string varName)
    {
        var v = fsm?.Fsm?.Variables?.GetFsmInt(varName);
        return v == null ? null : v.Value;
    }

    /// <summary>读 FsmBool 变量。</summary>
    public static bool? GetBool(PlayMakerFSM fsm, string varName)
    {
        var v = fsm?.Fsm?.Variables?.GetFsmBool(varName);
        return v == null ? null : v.Value;
    }

    /// <summary>读 FsmString 变量。</summary>
    public static string? GetString(PlayMakerFSM fsm, string varName)
    {
        var v = fsm?.Fsm?.Variables?.GetFsmString(varName);
        return v == null ? null : v.Value;
    }

    /// <summary>枚举 FSM 全部状态名（调试/探针用）。</summary>
    public static IReadOnlyList<string> StateNames(PlayMakerFSM fsm)
        => fsm?.Fsm?.States?.Select(s => s.Name).ToList() ?? new List<string>();

    /// <summary>枚举 FSM 全部事件名（调试/探针用）。</summary>
    public static IReadOnlyList<string> EventNames(PlayMakerFSM fsm)
        => fsm?.Fsm?.Events?.Select(e => e.Name).ToList() ?? new List<string>();
}
