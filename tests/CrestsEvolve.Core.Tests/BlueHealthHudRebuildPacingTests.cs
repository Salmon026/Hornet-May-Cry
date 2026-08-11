using CrestsEvolve.Core.Health;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class BlueHealthHudRebuildPacingTests
{
    [Fact]
    public void BeginZero_IsDone()
    {
        var pacing = new BlueHealthHudRebuildPacing();

        pacing.Begin(0);

        Assert.True(pacing.IsDone);
    }

    [Fact]
    public void WaitsForOldMasksToClear_BeforeFirstSend()
    {
        var pacing = new BlueHealthHudRebuildPacing();
        pacing.Begin(3);

        Assert.Equal(BlueHealthHudRebuildPacing.Phase.WaitingForClear, pacing.Current);

        pacing.OnMaskCount(2);
        Assert.Equal(BlueHealthHudRebuildPacing.Phase.WaitingForClear, pacing.Current);

        pacing.OnMaskCount(0);
        Assert.Equal(BlueHealthHudRebuildPacing.Phase.ReadyToSend, pacing.Current);
    }

    [Fact]
    public void FullRebuild_SendsOneEventPerCycle()
    {
        var pacing = new BlueHealthHudRebuildPacing();
        pacing.Begin(3);
        pacing.OnMaskCount(0);

        // 第一格
        pacing.PrepareToSend(0);
        Assert.True(pacing.ShouldSendEvent);
        pacing.OnEventSent();
        Assert.Equal(BlueHealthHudRebuildPacing.Phase.WaitingForQueueConsumed, pacing.Current);
        Assert.Equal(3, pacing.RemainingQueue);

        // 队列未消耗不推进
        pacing.OnQueueChanged(3);
        Assert.Equal(BlueHealthHudRebuildPacing.Phase.WaitingForQueueConsumed, pacing.Current);

        // 队列消耗 → 等面罩生成
        pacing.OnQueueChanged(2);
        Assert.Equal(BlueHealthHudRebuildPacing.Phase.WaitingForMaskAdded, pacing.Current);
        Assert.Equal(2, pacing.RemainingQueue);
        pacing.OnMaskCount(0);
        Assert.Equal(BlueHealthHudRebuildPacing.Phase.WaitingForMaskAdded, pacing.Current);
        pacing.OnMaskCount(1);
        Assert.Equal(BlueHealthHudRebuildPacing.Phase.WaitingForIdleFrame, pacing.Current);

        // 一帧后回 Idle，准备发下一格
        pacing.Tick();
        Assert.Equal(BlueHealthHudRebuildPacing.Phase.ReadyToSend, pacing.Current);

        // 第二格
        pacing.PrepareToSend(1);
        Assert.True(pacing.ShouldSendEvent);
        pacing.OnEventSent();
        pacing.OnQueueChanged(1);
        pacing.OnMaskCount(2);
        pacing.Tick();

        // 第三格
        pacing.PrepareToSend(2);
        Assert.True(pacing.ShouldSendEvent);
        pacing.OnEventSent();
        pacing.OnQueueChanged(0);
        pacing.OnMaskCount(3);
        pacing.Tick();

        Assert.True(pacing.IsDone);
        Assert.Equal(0, pacing.RemainingQueue);
    }

    [Fact]
    public void IdleWait_RequiresOneFrame()
    {
        var pacing = new BlueHealthHudRebuildPacing();
        pacing.Begin(1);
        pacing.OnMaskCount(0);
        pacing.PrepareToSend(0);
        pacing.OnEventSent();
        pacing.OnQueueChanged(0);
        pacing.OnMaskCount(1);

        Assert.Equal(BlueHealthHudRebuildPacing.Phase.WaitingForIdleFrame, pacing.Current);
        pacing.Tick();
        Assert.Equal(0, pacing.RemainingQueue);
        Assert.True(pacing.IsDone);
    }
}
