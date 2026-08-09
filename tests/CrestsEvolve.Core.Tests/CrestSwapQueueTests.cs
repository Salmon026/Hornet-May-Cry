using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class CrestSwapQueueTests
{
    private static SwapRequest Request(
        string to = "reaper",
        SwapOrigin origin = SwapOrigin.Standing,
        int requestedFrame = 10,
        int earliestFrame = 11,
        double requestedUnscaledTime = 0,
        double timeoutSeconds = 1.5) =>
        new(
            RequestId: 1,
            FromCrest: "hunter",
            ToCrest: to,
            Origin: origin,
            RequestedFrame: requestedFrame,
            RequestedUnscaledTime: requestedUnscaledTime,
            EarliestFrame: earliestFrame,
            TimeoutSeconds: timeoutSeconds,
            PreserveSilk: true,
            PreserveMarkedHealth: false,
            Reason: "test");

    [Fact]
    public void Enqueue_FirstRequest_BecomesCurrent()
    {
        var queue = new CrestSwapQueue();

        queue.Enqueue(Request(to: "reaper"));

        Assert.True(queue.HasRequest);
        Assert.Equal("reaper", queue.Current!.ToCrest);
        Assert.False(queue.IsDashOrigin);
    }

    [Fact]
    public void Enqueue_Override_LastTargetWins_AndDashFlagIsSticky()
    {
        var queue = new CrestSwapQueue();
        queue.Enqueue(Request(to: "reaper", origin: SwapOrigin.Dash));
        queue.Enqueue(Request(to: "wanderer", origin: SwapOrigin.Standing));

        Assert.Equal("wanderer", queue.Current!.ToCrest);
        Assert.True(queue.IsDashOrigin);

        queue.Enqueue(Request(to: "spell", origin: SwapOrigin.Airborne));
        Assert.Equal("spell", queue.Current.ToCrest);
        Assert.True(queue.IsDashOrigin);
    }

    [Fact]
    public void Enqueue_NonDashThenDash_KeepsDashFlag()
    {
        var queue = new CrestSwapQueue();
        queue.Enqueue(Request(to: "reaper", origin: SwapOrigin.Standing));

        queue.Enqueue(Request(to: "spell", origin: SwapOrigin.Dash));

        Assert.Equal("spell", queue.Current!.ToCrest);
        Assert.True(queue.IsDashOrigin);
    }

    [Fact]
    public void TryDequeue_RespectsEarliestStableFrame()
    {
        var queue = new CrestSwapQueue();
        queue.Enqueue(Request(earliestFrame: 20, requestedUnscaledTime: 0));

        Assert.Null(queue.TryDequeue(19, 0.1));
        Assert.True(queue.HasRequest);

        Assert.NotNull(queue.TryDequeue(20, 0.1));
        Assert.False(queue.HasRequest);
    }

    [Fact]
    public void TryDequeue_SafetyGate_BlocksUntilSafe()
    {
        var queue = new CrestSwapQueue();
        queue.Enqueue(Request(earliestFrame: 11, requestedUnscaledTime: 0));
        var unsafeFrames = 13;

        Assert.Null(queue.TryDequeue(12, 0.1, _ => unsafeFrames < 13));
        Assert.True(queue.HasRequest);

        unsafeFrames = 12;
        Assert.NotNull(queue.TryDequeue(12, 0.1, _ => unsafeFrames < 13));
        Assert.False(queue.HasRequest);
    }

    [Fact]
    public void TryDequeue_Timeout_CancelsRequest()
    {
        var queue = new CrestSwapQueue();
        queue.Enqueue(Request(requestedUnscaledTime: 0, timeoutSeconds: 1.5));

        Assert.Null(queue.TryDequeue(11, 1.6));
        Assert.False(queue.HasRequest);
        Assert.Null(queue.Current);
    }

    [Fact]
    public void TryDequeue_ConsumesRequest_AndResetsDashFlag()
    {
        var queue = new CrestSwapQueue();
        queue.Enqueue(Request(origin: SwapOrigin.Dash, earliestFrame: 11, requestedUnscaledTime: 0));

        var request = queue.TryDequeue(11, 0.1);

        Assert.NotNull(request);
        Assert.False(queue.HasRequest);
        Assert.False(queue.IsDashOrigin);
        Assert.Null(queue.TryDequeue(12, 0.2));
    }

    [Fact]
    public void Cancel_ClearsRequestAndDashFlag()
    {
        var queue = new CrestSwapQueue();
        queue.Enqueue(Request(origin: SwapOrigin.Dash));

        queue.Cancel();

        Assert.False(queue.HasRequest);
        Assert.False(queue.IsDashOrigin);
        Assert.Null(queue.Current);
    }

    [Fact]
    public void Enqueue_InvalidRequest_Throws()
    {
        var queue = new CrestSwapQueue();

        Assert.Throws<ArgumentNullException>(() => queue.Enqueue(null!));
        Assert.Throws<ArgumentException>(() => queue.Enqueue(Request(to: "  ")));
        Assert.Throws<ArgumentOutOfRangeException>(() => queue.Enqueue(Request(timeoutSeconds: 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => queue.Enqueue(Request(requestedFrame: -1)));
    }
}
