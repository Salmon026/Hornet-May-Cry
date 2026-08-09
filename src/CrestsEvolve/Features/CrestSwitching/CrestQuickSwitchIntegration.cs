using System;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;
using GlobalSettings;
using UnityEngine;
using CrestsEvolve.Core.CrestSwitching;
using CrestsEvolve.Core.State;
using CrestsEvolve.GameInterop.CrestSwitching;
using CrestsEvolve.GameInterop.Input;
using CrestsEvolve.Patches;

namespace CrestsEvolve.Features.CrestSwitching;

/// <summary>
/// 快捷切换门面：负责配置、输入帧处理、队列与安全帧编排；
/// 具体能力已拆分到 NativeInputAdapter / DashSafetyPolicy / CrestSwapQueue /
/// CrestNameProvider / CrestSwitchService / CrestQuickSwitchPatches。
///
/// 设计目标：
/// 1. 本类不是独立 BepInEx 插件，不声明 BepInPlugin，生命周期由 ModBootstrap 管理。
/// 2. 主功能键、上下左右全部读取游戏 inputActions，尊重游戏内重新绑定和手柄映射；
///    反射失败时禁用输入，不再退回固定 KeyCode 或 Unity Horizontal/Vertical 轴。
/// 3. 冲刺期间只记录切换请求；等冲刺结束并经过安全帧窗口后再切换。
///    对来自冲刺的请求，在切换前后清除冲刺标志并归零残留水平速度，避免角色持续向前滑行。
/// </summary>
public sealed class CrestQuickSwitchIntegration : IDisposable
{
    private const int UpMask = DirectionMasks.Up;
    private const int DownMask = DirectionMasks.Down;
    private const int LeftMask = DirectionMasks.Left;
    private const int RightMask = DirectionMasks.Right;

    private static CrestQuickSwitchIntegration? _instance;

    private readonly ManualLogSource _log;
    private readonly HarmonyLib.Harmony _harmony;
    private readonly NativeInputAdapter _input;
    private readonly HeroReflectionCache _heroReflection;
    private readonly DashSafetyPolicy _safety;
    private readonly CrestSwapQueue _queue = new();
    private readonly CrestNameProvider _names;
    private readonly CrestSwitchService _switchService;

    private readonly ConfigEntry<bool> _enabled;
    private readonly ConfigEntry<float> _longPressThreshold;
    private readonly ConfigEntry<float> _specialPressThreshold;
    private readonly ConfigEntry<float> _cooldownSeconds;
    private readonly ConfigEntry<int> _dashSettleFrames;
    private readonly ConfigEntry<string> _mainActionCandidates;
    private readonly ConfigEntry<bool> _verboseLogging;

    private HeroController? _hero;
    private bool _disposed;

    private float _nextSwapTime;
    private float _mainKeyDownTime = -1f;
    private int _lastChosenDirMask;
    private bool _swappedThisPress;
    private bool _specialTriggeredThisPress;
    private int _lastTriggeredDirMask;
    private bool _lastTriggeredLong;
    private bool _previousMainHeld;
    private int _previousDirectionMask;
    private long _nextRequestId = 1;

    private CrestQuickSwitchIntegration(
        ManualLogSource log,
        ConfigFile config,
        HarmonyLib.Harmony harmony)
    {
        _log = log;
        _harmony = harmony;

        _enabled = config.Bind(
            "CrestQuickSwitch",
            "Enabled",
            true,
            "Enable directional crest quick switching.");

        _longPressThreshold = config.Bind(
            "CrestQuickSwitch",
            "LongPressThresholdSeconds",
            0.20f,
            "Holding the main action for at least this duration selects the secondary crest.");

        _specialPressThreshold = config.Bind(
            "CrestQuickSwitch",
            "SpecialPressThresholdSeconds",
            3.0f,
            "Holding the main action without a direction toggles Cursed/Cloakless crest.");

        _cooldownSeconds = config.Bind(
            "CrestQuickSwitch",
            "CooldownSeconds",
            0.30f,
            "Minimum time between two crest switches.");

        var invulnerabilitySeconds = config.Bind(
            "CrestQuickSwitch",
            "SwapInvulnerabilitySeconds",
            0.10f,
            "Short protection applied when a queued switch is committed.");

        _dashSettleFrames = config.Bind(
            "CrestQuickSwitch",
            "DashSettleFrames",
            3,
            "Frames to wait after the final dash frame before changing crest. Increase to 4-5 if another movement mod still leaves dash velocity behind.");

        var postSwapRecoveryFrames = config.Bind(
            "CrestQuickSwitch",
            "PostSwapRecoveryFrames",
            2,
            "Frames after a dash-origin switch during which stale dash flags and horizontal velocity are cleared.");

        var queenCrestId = config.Bind(
            "CrestQuickSwitch",
            "QueenCrestId",
            "Yen",
            "Internal ID/name used by the custom Silk Mother/Queen crest.");

        _mainActionCandidates = config.Bind(
            "CrestQuickSwitch",
            "MainActionCandidates",
            "taunt,ringTaunt,quickMap,dreamNail,inventory,cast",
            "Comma-separated game inputActions member names. The first existing action is used as the quick-switch modifier.");

        var replenishAllCrestsAtBench = config.Bind(
            "CrestQuickSwitch",
            "ReplenishAllCrestsAtBench",
            false,
            "Legacy behavior from the standalone mod. Disabled by default because the overhaul should eventually replenish virtual tool inventories without temporarily changing crests.");

        _verboseLogging = config.Bind(
            "CrestQuickSwitch",
            "VerboseLogging",
            false,
            "Write input binding, queue, dash recovery, and switch diagnostics.");

        _heroReflection = new HeroReflectionCache(log);
        _input = new NativeInputAdapter(log);
        _safety = new DashSafetyPolicy(() => Math.Max(1, _dashSettleFrames.Value));
        _names = new CrestNameProvider(queenCrestId);
        _switchService = new CrestSwitchService(
            log,
            _heroReflection,
            invulnerabilitySeconds,
            replenishAllCrestsAtBench,
            queenCrestId,
            postSwapRecoveryFrames);
    }

    public static CrestQuickSwitchIntegration Install(
        ManualLogSource log,
        ConfigFile config,
        HarmonyLib.Harmony harmony)
    {
        if (_instance != null) return _instance;

        var feature = new CrestQuickSwitchIntegration(log, config, harmony);
        _instance = feature;

        harmony.CreateClassProcessor(typeof(CrestQuickSwitchHeroAwakePatch)).Patch();
        harmony.CreateClassProcessor(typeof(CrestQuickSwitchHeroUpdatePatch)).Patch();
        harmony.CreateClassProcessor(typeof(CrestQuickSwitchBenchReplenishPatch)).Patch();

        feature.AttachHero(HeroController.instance);
        log.LogInfo("Crest quick switch integrated into CrestsEvolve.");
        return feature;
    }

    internal static CrestQuickSwitchIntegration? Instance => _instance;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _input.Reset();
        _queue.Cancel();
        _safety.Reset();
        _hero = null;
        _instance = null;
    }

    internal void AttachHero(HeroController? hero)
    {
        if (_disposed || hero == null) return;
        if (ReferenceEquals(_hero, hero)) return;

        _hero = hero;
        _heroReflection.Initialize(hero);
        _input.Bind(hero, ParseCandidates(_mainActionCandidates.Value));
        ResetPressState();
        _previousMainHeld = false;
        _previousDirectionMask = 0;

        Trace("Attached HeroController and refreshed native input bindings.");
    }

    internal void OnHeroUpdate(HeroController hero)
    {
        if (_disposed || !_enabled.Value) return;
        AttachHero(hero);

        if (_hero == null || _hero.playerData == null) return;

        _input.RefreshIfActionSetChanged(_hero, ParseCandidates(_mainActionCandidates.Value));
        TrackUnsafeFrames();
        RunPostSwapRecovery();
        TryConsumeQueuedSwap();

        if (_switchService.IsReplenishLooping || _switchService.IsApplyingSwap) return;
        if (!_input.IsReady) return;

        InputFrame frame = _input.ReadFrame();
        ProcessInputFrame(frame);
    }

    internal bool TryReplenishAllCrestsAtBench(
        ref bool doReplenish,
        ToolItemManager.ReplenishMethod method) =>
        _hero == null
            ? true
            : _switchService.TryReplenishAllCrestsAtBench(ref doReplenish, method, _hero, _names);

    private void ProcessInputFrame(InputFrame frame)
    {
        bool mainDown = frame.MainPressed || (frame.MainHeld && !_previousMainHeld);
        bool mainUp = frame.MainReleased || (!frame.MainHeld && _previousMainHeld);
        int downMask = frame.DirectionMask & ~_previousDirectionMask;

        _previousMainHeld = frame.MainHeld;
        _previousDirectionMask = frame.DirectionMask;

        if (mainDown)
        {
            _mainKeyDownTime = Time.unscaledTime;
            ResetPressState();
        }

        if (mainUp || (_mainKeyDownTime >= 0f && !frame.MainHeld))
        {
            _mainKeyDownTime = -1f;
            ResetPressState();
            return;
        }

        if (!frame.MainHeld) return;
        if (_mainKeyDownTime < 0f) _mainKeyDownTime = Time.unscaledTime;

        int chosenDir = ChooseDirection(frame.DirectionMask, downMask);
        float holdDuration = Time.unscaledTime - _mainKeyDownTime;

        if (chosenDir == 0 && !_specialTriggeredThisPress &&
            holdDuration >= Math.Max(0.1f, _specialPressThreshold.Value))
        {
            HandleSpecialSwap();
            _specialTriggeredThisPress = true;
            _nextSwapTime = Time.unscaledTime + Math.Max(0f, _cooldownSeconds.Value);
            return;
        }

        if (chosenDir == 0 || Time.unscaledTime < _nextSwapTime) return;

        bool isLong = holdDuration >= Math.Max(0.01f, _longPressThreshold.Value);
        bool directionChanged = chosenDir != _lastTriggeredDirMask;
        bool modeChangedSameDirection = !directionChanged && isLong != _lastTriggeredLong;
        bool shouldTrigger = directionChanged || (!_swappedThisPress && modeChangedSameDirection);
        if (!shouldTrigger) return;

        PerformDirectionalSwap(chosenDir, isLong);
    }

    private void ResetPressState()
    {
        _lastChosenDirMask = 0;
        _lastTriggeredDirMask = 0;
        _lastTriggeredLong = false;
        _swappedThisPress = false;
        _specialTriggeredThisPress = false;
    }

    private void HandleSpecialSwap()
    {
        if (_hero?.playerData == null) return;

        string current = _hero.playerData.CurrentCrestID;
        string? cursed = SafeCrestName(() => Gameplay.CursedCrest);
        string cloakless = SafeCrestName(() => Gameplay.CloaklessCrest) ?? "Cloakless Crest";
        if (string.IsNullOrWhiteSpace(cursed)) return;

        RequestSwap(current == cursed ? cloakless : cursed, "SPECIAL_3S");
    }

    private void PerformDirectionalSwap(int directionMask, bool isLong)
    {
        if (_hero?.playerData == null) return;

        string current = _hero.playerData.CurrentCrestID;
        string? target = _names.ResolveDirectionTarget(current, directionMask, isLong);
        if (string.IsNullOrWhiteSpace(target) || target == current) return;

        RequestSwap(target, isLong ? "LONG" : "SHORT");
        _lastTriggeredDirMask = directionMask;
        _lastTriggeredLong = isLong;
        _swappedThisPress = true;
        _nextSwapTime = Time.unscaledTime + Math.Max(0f, _cooldownSeconds.Value);
    }

    private void RequestSwap(string targetName, string reason)
    {
        if (_hero?.playerData == null || string.IsNullOrWhiteSpace(targetName)) return;

        bool dashActive = _heroReflection.IsDashLikeActive(_hero);
        bool safe = _switchService.IsSafeToSwapNow(_hero);
        bool dashSettled = _safety.HasDashSettled(Time.frameCount);

        if (safe && dashSettled)
        {
            _switchService.TryApply(targetName, reason, fromDash: false, _hero);
            return;
        }

        SwapOrigin origin = dashActive ||
            Time.frameCount - _safety.LastDashFrame <= Math.Max(1, _dashSettleFrames.Value)
            ? SwapOrigin.Dash
            : _heroReflection.IsAttackOrChargeActive(_hero) ? SwapOrigin.Attack : SwapOrigin.Unknown;

        _queue.Enqueue(new SwapRequest(
            RequestId: _nextRequestId++,
            FromCrest: _hero.playerData.CurrentCrestID,
            ToCrest: targetName,
            Origin: origin,
            RequestedFrame: Time.frameCount,
            RequestedUnscaledTime: Time.unscaledTime,
            EarliestFrame: _safety.EarliestFrame(Time.frameCount),
            TimeoutSeconds: 3600d,
            PreserveSilk: true,
            PreserveMarkedHealth: false,
            Reason: reason));

        Trace(
            $"Queued crest switch -> {targetName}; reason={reason}; " +
            $"dash={_queue.IsDashOrigin}; earliestFrame={_safety.EarliestFrame(Time.frameCount)}");
    }

    private void TryConsumeQueuedSwap()
    {
        if (_hero?.playerData == null) return;

        var request = _queue.TryDequeue(
            Time.frameCount,
            Time.unscaledTime,
            _ => _switchService.IsSafeToSwapNow(_hero) && _safety.HasDashSettled(Time.frameCount));

        if (request is null) return;
        if (string.IsNullOrWhiteSpace(request.ToCrest) || request.ToCrest == _hero.playerData.CurrentCrestID) return;

        bool fromDash = request.Origin is SwapOrigin.Dash or SwapOrigin.BackDash or SwapOrigin.DashAttack;
        string reason = (request.Reason ?? "QUEUED") + (fromDash ? "_DASH_SAFE" : "_SAFE");
        _switchService.TryApply(request.ToCrest, reason, fromDash, _hero);
    }

    private void TrackUnsafeFrames()
    {
        if (_hero == null) return;

        bool dash = _heroReflection.IsDashLikeActive(_hero);
        bool unsafeNow = dash ||
                         _heroReflection.IsAttackOrChargeActive(_hero) ||
                         !_heroReflection.HasControl(_hero);
        _safety.RecordFrame(Time.frameCount, dash, unsafeNow);
    }

    private void RunPostSwapRecovery()
    {
        if (!_switchService.PostSwapWasFromDash || _hero == null) return;
        if (Time.frameCount > _switchService.PostSwapRecoveryUntilFrame)
        {
            _switchService.EndPostSwapRecovery();
            return;
        }

        _heroReflection.NormalizeDashExit(_hero, zeroHorizontalVelocity: true);
        Trace($"Dash post-swap recovery frame {Time.frameCount}/{_switchService.PostSwapRecoveryUntilFrame}");
    }

    private static string? SafeCrestName(Func<ToolCrest> getter)
    {
        try { return getter()?.name; }
        catch { /* crest may not exist until later game state */ return null; }
    }

    private int ChooseDirection(int heldMask, int downMask)
    {
        if (BitCount(downMask) == 1)
        {
            _lastChosenDirMask = downMask;
            return downMask;
        }

        if (BitCount(heldMask) == 1)
        {
            _lastChosenDirMask = heldMask;
            return heldMask;
        }

        if (heldMask != 0 && _lastChosenDirMask != 0 && (heldMask & _lastChosenDirMask) != 0)
            return _lastChosenDirMask;

        return 0;
    }

    private static int BitCount(int value)
    {
        int count = 0;
        while (value != 0)
        {
            value &= value - 1;
            count++;
        }
        return count;
    }

    private static string[] ParseCandidates(string value) =>
        (value ?? string.Empty)
        .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
        .Select(x => x.Trim())
        .Where(x => x.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    private void Trace(string message)
    {
        if (_verboseLogging.Value) _log.LogInfo($"[CrestQuickSwitch] {message}");
    }
}
