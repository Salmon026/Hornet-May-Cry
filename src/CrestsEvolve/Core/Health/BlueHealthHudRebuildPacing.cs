using System;

namespace CrestsEvolve.Core.Health;

/// <summary>
/// 蓝血 HUD 重建的发送节奏状态机（纯逻辑，可单测）：
/// 清空旧面罩 → 记录基线 → 发一格 ADD QUEUED BLUE HEALTH →
/// 等 FSM 消耗队列 → 等 BlueHealth.ActiveCount 增加（面罩真正生成）→
/// 等一帧回到 Idle → 发下一格；队列为 0 时完成。
/// 驱动方（Unity 协程）负责喂入当前队列数/面罩数并执行超时。
/// </summary>
public sealed class BlueHealthHudRebuildPacing
{
    public enum Phase
    {
        Idle,
        WaitingForClear,
        ReadyToSend,
        WaitingForQueueConsumed,
        WaitingForMaskAdded,
        WaitingForIdleFrame,
        Done,
    }

    public Phase Current { get; private set; } = Phase.Idle;
    public int RemainingQueue { get; private set; }
    public bool ShouldSendEvent { get; private set; }
    public int FramesInIdleWait { get; private set; }
    public bool IsDone => Current == Phase.Done;

    private int _maskBaseline;

    public void Begin(int target)
    {
        RemainingQueue = Math.Max(0, target);
        Current = RemainingQueue == 0 ? Phase.Done : Phase.WaitingForClear;
        ShouldSendEvent = false;
        FramesInIdleWait = 0;
        _maskBaseline = 0;
    }

    public void OnMaskCount(int count)
    {
        switch (Current)
        {
            case Phase.WaitingForClear:
                if (count <= 0)
                {
                    Current = Phase.ReadyToSend;
                    _maskBaseline = 0;
                }
                break;

            case Phase.WaitingForMaskAdded:
                if (count > _maskBaseline)
                {
                    Current = Phase.WaitingForIdleFrame;
                    FramesInIdleWait = 0;
                }
                break;
        }
    }

    /// <summary>发送前记录当前面罩数作为“下一格生成前”的基线。</summary>
    public void PrepareToSend(int currentMaskCount)
    {
        if (Current != Phase.ReadyToSend) return;
        _maskBaseline = currentMaskCount;
        ShouldSendEvent = true;
    }

    public void OnEventSent()
    {
        if (Current != Phase.ReadyToSend) return;
        ShouldSendEvent = false;
        Current = Phase.WaitingForQueueConsumed;
    }

    public void OnQueueChanged(int currentQueue)
    {
        if (Current != Phase.WaitingForQueueConsumed) return;
        if (currentQueue >= RemainingQueue) return; // 尚未被 CanAddBlueHealth 消耗
        RemainingQueue = Math.Max(0, currentQueue);
        Current = Phase.WaitingForMaskAdded;
    }

    public void Tick()
    {
        if (Current != Phase.WaitingForIdleFrame) return;
        FramesInIdleWait++;
        if (FramesInIdleWait < 1) return;

        Current = RemainingQueue > 0 ? Phase.ReadyToSend : Phase.Done;
        ShouldSendEvent = false;
    }
}
