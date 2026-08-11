using System;
using BepInEx.Logging;

namespace CrestsEvolve.Features.Rage;

/// <summary>
/// 收割者普通亡怒副作用：亡怒期间保持原版 Reaper 强化（IsInReaperMode + 剩余时间刷新）。
/// </summary>
public sealed class ReaperRageDriver : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly Func<bool> _isReaperRageActive;
    private readonly Action _activateRage;
    private readonly Action _refreshDuration;
    private bool _active;

    public ReaperRageDriver(
        ManualLogSource log,
        Func<bool> isReaperRageActive,
        Action activateRage,
        Action refreshDuration)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _isReaperRageActive = isReaperRageActive ?? throw new ArgumentNullException(nameof(isReaperRageActive));
        _activateRage = activateRage ?? throw new ArgumentNullException(nameof(activateRage));
        _refreshDuration = refreshDuration ?? throw new ArgumentNullException(nameof(refreshDuration));
    }

    public void Tick()
    {
        var active = _isReaperRageActive();
        if (active && !_active)
        {
            _active = true;
            _activateRage();
            _log.LogDebug("[ReaperRage] vanilla Reaper mode forced active.");
        }
        else if (!active && _active)
        {
            _active = false;
            _log.LogDebug("[ReaperRage] vanilla Reaper mode no longer forced.");
        }

        if (_active) _refreshDuration();
    }

    public void Dispose()
    {
        _active = false;
    }
}
