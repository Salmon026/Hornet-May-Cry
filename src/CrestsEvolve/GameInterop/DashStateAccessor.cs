using System;
using BepInEx.Logging;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// “长按冲刺跑”状态读取（迅捷步伐 0.8 秒累计）：
/// cState.isSprinting / dashing + InputHandler.Instance.inputActions.Dash.IsPressed（E1 反编译）。
/// </summary>
public sealed class DashStateAccessor
{
    private readonly ManualLogSource _log;
    private bool _warned;

    public DashStateAccessor(ManualLogSource log)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
    }

    public bool IsDashSprintActive()
    {
        try
        {
            var hero = HeroController.instance;
            if (hero == null || hero.cState == null) return false;
            if (hero.cState.isSprinting || hero.cState.dashing)
            {
                return IsDashPressed();
            }
            return false;
        }
        catch (Exception ex)
        {
            if (!_warned)
            {
                _warned = true;
                _log.LogWarning($"[DashState] dash sprint query failed: {ex.Message}");
            }
            return false;
        }
    }

    private static bool IsDashPressed()
    {
        var handler = InputHandler.Instance;
        if (handler == null || handler.inputActions == null || handler.inputActions.Dash == null) return true;
        return handler.inputActions.Dash.IsPressed;
    }
}
