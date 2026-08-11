using System;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// REA-060 丝球自动收集：对 ObjectPool 生成的 "Reaper Silk Bundle" 做一次性 FSM 修改
/// （自然消失转 Collect、禁用 Get Silk 相机震动、缚丝完成通知收集）。
/// 对象/FSM 路径为 BetterReaper E3 候选；未命中只警告一次并整体禁用该子功能。
/// </summary>
public static class ReaperSilkBundleAutoCollect
{
    public static bool Enabled { get; set; }

    private const string FsmName = "Control";
    private const string GetSilkState = "Get Silk";
    private const string CollectableState = "Collectable";
    private const string CollectState = "Collect";
    private const string DisappearEvent = "DISAPPEAR";

    private static readonly HashSet<SilkOrbMarker> _markers = new();
    private static bool _failed;
    private static bool _warned;

    public static void Postfix(GameObject obj, GameObject prefab)
    {
        if (!Enabled || _failed) return;
        if (obj == null || prefab == null || prefab.name != "Reaper Silk Bundle") return;
        if (obj.GetComponent<SilkOrbMarker>() != null) return;

        var fsmComponent = obj.GetComponents<PlayMakerFSM>()
            .FirstOrDefault(f => f != null && f.Fsm != null && f.Fsm.Name == FsmName);
        if (fsmComponent == null)
        {
            Fail("Control FSM not found on Reaper Silk Bundle");
            return;
        }

        try
        {
            var fsm = fsmComponent.Fsm;
            var getSilk = fsm.GetState(GetSilkState);
            var collectable = fsm.GetState(CollectableState);
            var collect = fsm.GetState(CollectState);
            if (getSilk == null || collectable == null || collect == null)
            {
                Fail($"one of states {GetSilkState}/{CollectableState}/{CollectState} missing");
                return;
            }

            DisableCameraShake(getSilk);
            RetargetDisappear(collectable, collect);

            var marker = obj.AddComponent<SilkOrbMarker>();
            marker.Fsm = fsmComponent;
            lock (_markers) _markers.Add(marker);
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
    }

    public static void NotifyBindCompleted()
    {
        if (!Enabled || _failed) return;
        SilkOrbMarker[] copy;
        lock (_markers) copy = _markers.ToArray();
        foreach (var marker in copy)
        {
            if (marker == null || marker.Fsm == null || marker.gameObject == null) continue;
            try
            {
                marker.Fsm.SetState(CollectState);
            }
            catch (Exception ex)
            {
                WarnOnce(ex);
            }
        }
    }

    private static void DisableCameraShake(FsmState getSilk)
    {
        var shake = getSilk.Actions.FirstOrDefault(
            a => a != null && a.GetType().Name.IndexOf("Shake", StringComparison.OrdinalIgnoreCase) >= 0);
        if (shake != null)
        {
            shake.Enabled = false;
            return;
        }
        if (getSilk.Actions.Length > 2)
        {
            getSilk.Actions[2].Enabled = false; // BetterReaper E3: index 2 is the camera shake
        }
    }

    private static void RetargetDisappear(FsmState collectable, FsmState collect)
    {
        var transition = collectable.Transitions.FirstOrDefault(t => t != null && t.EventName == DisappearEvent);
        if (transition == null) return;
        transition.ToFsmState = collect;
    }

    private static void Fail(string reason)
    {
        _failed = true;
        Enabled = false;
        WarnOnce(new InvalidOperationException(reason));
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        Debug.LogWarning($"[ReaperSilkBundle] {ex.GetType().Name}: {ex.Message}");
    }

    private sealed class SilkOrbMarker : MonoBehaviour
    {
        public PlayMakerFSM? Fsm;

        private void OnDestroy()
        {
            lock (_markers) _markers.Remove(this);
        }
    }
}
