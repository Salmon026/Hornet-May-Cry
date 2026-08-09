using System;

namespace CrestsEvolve.Core.CrestSwitching;

/// <summary>
/// 冲刺/不安全状态的安全帧纯逻辑（CREST_SWITCH_SAFETY.md）。
/// 由调用方每帧提供 dash/unsafe 布尔值，本类只做帧号计算，不接触 Unity。
/// </summary>
public sealed class DashSafetyPolicy
{
    private readonly Func<int> _dashSettleFramesProvider;
    private int _lastDashFrame = int.MinValue / 2;
    private int _lastUnsafeFrame = int.MinValue / 2;

    public DashSafetyPolicy(Func<int> dashSettleFramesProvider)
    {
        _dashSettleFramesProvider = dashSettleFramesProvider ?? throw new ArgumentNullException(nameof(dashSettleFramesProvider));
    }

    public int LastDashFrame => _lastDashFrame;
    public int LastUnsafeFrame => _lastUnsafeFrame;

    public void RecordFrame(int frame, bool dashActive, bool unsafeNow)
    {
        if (dashActive) _lastDashFrame = frame;
        if (unsafeNow) _lastUnsafeFrame = frame;
    }

    public bool HasDashSettled(int currentFrame)
    {
        int requiredFrames = Math.Max(1, _dashSettleFramesProvider());
        return currentFrame - _lastDashFrame >= requiredFrames;
    }

    public int EarliestFrame(int currentFrame) =>
        Math.Max(currentFrame + 1, _lastUnsafeFrame + 1);

    public void Reset()
    {
        _lastDashFrame = int.MinValue / 2;
        _lastUnsafeFrame = int.MinValue / 2;
    }
}
