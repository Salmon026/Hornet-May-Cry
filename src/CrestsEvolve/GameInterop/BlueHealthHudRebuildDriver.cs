using System.Collections;
using BepInEx.Logging;
using CrestsEvolve.Core.Health;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 蓝血 HUD 重建驱动：按原版 Blue Health Control FSM 的空闲周期逐格发送
/// ADD QUEUED BLUE HEALTH，避免同步连发导致 FSM 丢事件（最多只加 1~2 格）。
/// 节奏由 BlueHealthHudRebuildPacing 纯状态机控制，本类只负责喂数据、发事件和超时。
/// </summary>
public sealed class BlueHealthHudRebuildDriver : MonoBehaviour
{
    private const double TimeoutSeconds = 2.0;

    private static ManualLogSource? _log;
    private static BlueHealthHudRebuildDriver? _instance;

    private readonly BlueHealthHudRebuildPacing _pacing = new();
    private Coroutine? _active;
    private double _lastProgressTime;
    private int _lastQueue;
    private string _reason = "";
    private int? _pendingTarget;
    private string? _pendingReason;
    private bool _warnedTimeout;

    public static void Configure(ManualLogSource log) => _log = log;

    public static void StartRebuild(int targetCount, string reason)
    {
        if (_instance == null)
        {
            var go = new GameObject("CrestsEvolveBlueHealthRebuild");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BlueHealthHudRebuildDriver>();
        }

        _instance.Begin(targetCount, reason);
    }

    public static bool IsRebuilding => _instance != null && _instance._active != null;

    /// <summary>重建进行中时只更新目标，不打断当前重建，避免掩码位置错乱。</summary>
    public static void RequestRebuild(int targetCount, string reason)
    {
        if (_instance == null)
        {
            StartRebuild(targetCount, reason);
            return;
        }
        _instance._pendingTarget = Math.Max(0, targetCount);
        _instance._pendingReason = reason;
    }

    private void Begin(int target, string reason)
    {
        if (_active != null)
        {
            _pendingTarget = Math.Max(0, target);
            _pendingReason = reason;
            return;
        }
        _reason = reason;
        _warnedTimeout = false;
        _active = StartCoroutine(RebuildRoutine(target));
    }

    private IEnumerator RebuildRoutine(int target)
    {
        var gm = GameManager.instance;
        if (gm == null || target <= 0)
        {
            _active = null;
            yield break;
        }

        gm.QueuedBlueHealth = target;
        _lastQueue = target;
        _lastProgressTime = Time.unscaledTimeAsDouble;
        _pacing.Begin(target);
        _log?.LogDebug($"[BlueHealthHud][probe] rebuild started: target={target} (reason={_reason})");

        while (!_pacing.IsDone)
        {
            yield return null; // 每帧先推进一次，保证 FSM 有完整帧处理当前状态

            _pacing.OnMaskCount(BlueHealth.ActiveCount);
            _pacing.OnQueueChanged(gm.QueuedBlueHealth);
            _pacing.Tick();

            if (_pacing.Current == BlueHealthHudRebuildPacing.Phase.ReadyToSend && !_pacing.ShouldSendEvent)
            {
                _pacing.PrepareToSend(BlueHealth.ActiveCount);
            }

            if (_pacing.ShouldSendEvent)
            {
                EventRegister.SendEvent(EventRegisterEvents.AddQueuedBlueHealth);
                _pacing.OnEventSent();
                _log?.LogDebug(
                    $"[BlueHealthHud][probe] queued blue health sent: remaining={_pacing.RemainingQueue} " +
                    $"(reason={_reason})");
            }

            if (_pacing.RemainingQueue != _lastQueue)
            {
                _lastProgressTime = Time.unscaledTimeAsDouble;
                _lastQueue = _pacing.RemainingQueue;
            }

            if (Time.unscaledTimeAsDouble - _lastProgressTime > TimeoutSeconds)
            {
                if (!_warnedTimeout)
                {
                    _warnedTimeout = true;
                    _log?.LogWarning(
                        $"[BlueHealthHud] rebuild timed out: phase={_pacing.Current} " +
                        $"queue={gm.QueuedBlueHealth} masks={BlueHealth.ActiveCount} target={target} " +
                        $"(reason={_reason})");
                }
                break;
            }
        }

        _active = null;
        if (_pendingTarget.HasValue && _pendingTarget.Value != target)
        {
            var next = _pendingTarget.Value;
            var nextReason = _pendingReason ?? _reason;
            _pendingTarget = null;
            _pendingReason = null;
            try
            {
                var coalescedGm = GameManager.instance;
                if (coalescedGm != null)
                {
                    coalescedGm.QueuedBlueHealth = 0;
                    EventRegister.SendEvent(EventRegisterEvents.UpdateBlueHealth);
                    coalescedGm.UpdateBlueHealth();
                }
            }
            catch (Exception ex)
            {
                _log?.LogWarning($"[BlueHealthHud] coalesced rebuild clear failed: {ex.Message}");
            }
            Begin(next, nextReason);
        }
    }
}
