using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class RageStateMachineTests
{
    private sealed class RecordingBehavior : IRageBehavior
    {
        public string CrestId => "test";
        public List<string> Calls { get; } = new();
        public bool EnterRageResult { get; set; } = true;
        public bool EnterSuperRageResult { get; set; } = true;
        public bool ShouldExitResult { get; set; }

        public bool CanEnterRage(RageContext context) => EnterRageResult;
        public bool CanEnterSuperRage(RageContext context) => EnterSuperRageResult;
        public bool ShouldExit(RageContext context) => ShouldExitResult;
        public void OnEnterRage(RageContext context) => Calls.Add("enter-rage");
        public void OnEnterSuperRage(RageContext context) => Calls.Add("enter-super");
        public void OnExit(RageMode previous, RageContext context) => Calls.Add($"exit:{previous}");
        public void Tick(double deltaSeconds, RageContext context) => Calls.Add("tick");
    }

    private static RageContext Ctx(
        int health = 1,
        int maxHealth = 5,
        bool fractured = false,
        bool blue = false,
        int stacks = 0,
        bool enhancing = false,
        bool manual = false) =>
        new(health, maxHealth, fractured, blue, stacks, enhancing, manual);

    [Fact]
    public void OneMask_AutoEntersRage()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior());

        machine.Update(Ctx(health: 1), 0);

        Assert.Equal(RageMode.Rage, machine.Current);
    }

    [Fact]
    public void FullHealth_DoesNotEnterRage()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior());

        machine.Update(Ctx(health: 5), 0);

        Assert.Equal(RageMode.None, machine.Current);
    }

    [Fact]
    public void SuperRage_AutoWhenOneMaskNoShieldNoBlue()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior());
        machine.Update(Ctx(health: 1), 0);

        machine.Update(Ctx(health: 1, fractured: false, blue: false), 0);

        Assert.Equal(RageMode.SuperRage, machine.Current);
    }

    [Fact]
    public void SuperRage_BlockedByFracturedMask()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior());
        machine.Update(Ctx(health: 1), 0);

        machine.Update(Ctx(health: 1, fractured: true, blue: false), 0);

        Assert.Equal(RageMode.Rage, machine.Current);
    }

    [Fact]
    public void SuperRage_ManualRequest_EntersEvenWhenAutoBlocked()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior());
        machine.Update(Ctx(health: 1), 0);

        machine.Update(Ctx(health: 1, blue: true, manual: true), 0);

        Assert.Equal(RageMode.SuperRage, machine.Current);
    }

    [Fact]
    public void HealedAboveOne_ExitsRage()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior());
        machine.Update(Ctx(health: 1), 0);

        machine.Update(Ctx(health: 3), 0);

        Assert.Equal(RageMode.None, machine.Current);
    }

    [Fact]
    public void Reset_ExitsAndNotifies()
    {
        var modes = new List<RageMode>();
        var machine = new RageStateMachine(new DefaultRageBehavior(), modes.Add);
        machine.Update(Ctx(health: 1), 0);

        machine.Reset(ResetReason.BenchRested);

        Assert.Equal(RageMode.None, machine.Current);
        Assert.Contains(RageMode.Rage, modes);
        Assert.Contains(RageMode.None, modes);
    }

    [Fact]
    public void BehaviorHooks_CalledOnTransitions()
    {
        var behavior = new RecordingBehavior();
        var machine = new RageStateMachine(behavior);
        machine.Update(Ctx(health: 1), 0);

        Assert.Contains("enter-rage", behavior.Calls);

        machine.Update(Ctx(health: 1, manual: true), 0);
        Assert.Contains("enter-super", behavior.Calls);

        behavior.ShouldExitResult = true;
        machine.Update(Ctx(health: 1), 0);
        Assert.Contains(behavior.Calls, c => c.StartsWith("exit:"));
    }

    [Fact]
    public void CustomBehavior_OverridesEntryRules()
    {
        var behavior = new RecordingBehavior();
        var machine = new RageStateMachine(behavior);

        machine.Update(Ctx(health: 5), 0);

        Assert.Equal(RageMode.Rage, machine.Current);
    }

    [Fact]
    public void Tick_CalledWhileActive()
    {
        var behavior = new RecordingBehavior();
        behavior.EnterSuperRageResult = false;
        var machine = new RageStateMachine(behavior);
        machine.Update(Ctx(health: 1), 0);
        behavior.Calls.Clear();

        machine.Update(Ctx(health: 1), 0);

        Assert.Contains("tick", behavior.Calls);
    }
}
