using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 收割者强攻（REA-060）：16/16 强化剩余时间图标；
/// 强化开始后的前 <see cref="ReaperStrongOptions.DropRateWindowSeconds"/> 秒内丝球掉率改为
/// 15/50/35，4 秒后恢复原版；强化期间再次缚丝完成会刷新并重置该窗口；
/// 强化期间丝球自然消失/缚丝完成自动收集；
/// 蓄力斩碰撞箱放大由 ReaperChargeSlashScalePatch 处理（目标 1.6）。
/// </summary>
public sealed class ReaperStrongAttackDriver : IDisposable
{
    public const string IconKey = "reaper.strong";
    public const string IconOwner = "reaper-strong";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly PassiveGate _gate;
    private readonly Func<bool> _isReaperModeActive;
    private readonly Func<float> _reaperSecondsLeft;
    private readonly ReaperStrongOptions _options;
    private readonly IClock _clock;
    private readonly int _max;
    private bool _enhanced;
    private bool _started;
    private bool _active;
    private double _enhancedSince;

    public ReaperStrongAttackDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        PassiveGate gate,
        Func<bool> isReaperModeActive,
        Func<float> reaperSecondsLeft,
        ReaperStrongOptions options,
        IClock clock,
        int max = 16)
    {
        _log = log;
        _events = events;
        _ledger = ledger;
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _isReaperModeActive = isReaperModeActive;
        _reaperSecondsLeft = reaperSecondsLeft;
        _options = options;
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _max = max;
        _gate.ActiveChanged += OnGateChanged;
    }

    /// <summary>强化开始后的前 4 秒（默认）丝球掉率覆盖窗口。</summary>
    public bool IsDropRateOverrideActive =>
        _enhanced && _active && _options.Enabled &&
        (_clock.Now - _enhancedSince) < _options.DropRateWindowSeconds;

    /// <summary>门控引用（测试与外部桥接读取）。</summary>
    public PassiveGate Gate => _gate;

    public void Start()
    {
        if (_started) return;
        _started = true;
        _events.BindCompleted += OnBindCompleted;
        _events.BenchRested += OnLifecycleReset;
        _events.PlayerDied += OnLifecycleReset;
        _events.SceneChanged += OnSceneChanged;
        Hide();
        OnGateChanged(_gate.IsActive);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_options.Enabled)
        {
            Reset("strong attack disabled");
            return;
        }
        if (!_active)
        {
            Reset("gate closed");
            return;
        }

        var active = SafeIsActive();
        if (active && !_enhanced)
        {
            _enhanced = true;
            _enhancedSince = _clock.Now;
            _log.LogDebug($"[ReaperStrong] enhancement entered; drop-rate window opened ({_options.DropRateWindowSeconds}s).");
        }

        if (active)
        {
            var seconds = Math.Max(0f, SafeSecondsLeft());
            var ticks = Math.Min(_max, (int)Math.Ceiling(seconds));
            _ledger.SetVisible(IconKey, IconOwner, true);
            _ledger.Set(IconKey, IconOwner, ticks);
        }
        else if (_enhanced)
        {
            Reset("enhancement ended");
        }
    }

    public void Dispose()
    {
        _started = false;
        _events.BindCompleted -= OnBindCompleted;
        _events.BenchRested -= OnLifecycleReset;
        _events.PlayerDied -= OnLifecycleReset;
        _events.SceneChanged -= OnSceneChanged;
        _gate.ActiveChanged -= OnGateChanged;
        Reset("driver disposed");
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) Reset("gate closed");
    }

    /// <summary>再次缚丝完成 = 强化刷新：重置前 4 秒掉率窗口。</summary>
    private void OnBindCompleted()
    {
        if (!_options.Enabled || !_active) return;
        if (!SafeIsActive()) return;
        _enhanced = true;
        _enhancedSince = _clock.Now;
        _log.LogDebug($"[ReaperStrong] enhancement refreshed; drop-rate window reset ({_options.DropRateWindowSeconds}s).");
    }

    private void OnSceneChanged(string scene) => OnLifecycleReset();

    private void OnLifecycleReset() => Reset("lifecycle reset");

    private void Reset(string reason)
    {
        var changed = _enhanced;
        _enhanced = false;
        _enhancedSince = 0;
        Hide();
        if (changed)
        {
            _log.LogDebug($"[ReaperStrong] reset ({reason}).");
        }
    }

    private void Hide()
    {
        _ledger.SetVisible(IconKey, IconOwner, false);
        _ledger.Set(IconKey, IconOwner, 0);
    }

    private bool SafeIsActive()
    {
        try
        {
            return _isReaperModeActive();
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[ReaperStrong] reaper mode query failed: {ex.Message}");
            return false;
        }
    }

    private float SafeSecondsLeft()
    {
        try
        {
            return _reaperSecondsLeft();
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[ReaperStrong] reaper duration query failed: {ex.Message}");
            return 0f;
        }
    }
}
