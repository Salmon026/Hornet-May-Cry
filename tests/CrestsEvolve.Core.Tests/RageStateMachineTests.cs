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
        public bool ShouldResetOnResult { get; set; } = true;
        public double Duration { get; set; } = 10.0;
        public int AttacksPerBonusValue { get; set; } = 2;
        public RageHealDecision HealDecision { get; set; } = RageHealDecision.Allow;
        public RageDamageResponse DamageResponse { get; set; } = RageDamageResponse.Keep;

        public bool CanEnterRage(RageContext context) => EnterRageResult;
        public bool CanEnterSuperRage(RageContext context) => EnterSuperRageResult;
        public bool CanManualSuperRage(RageContext context) => true;
        public bool ShouldExit(RageContext context) => ShouldExitResult;
        public bool ShouldResetOn(ResetReason reason) => ShouldResetOnResult;
        public double SuperRageDurationSeconds => Duration;
        public int AttacksPerBonus => AttacksPerBonusValue;
        public RageHealDecision HandleHealRequest(RageContext context, RageHealRequest heal) => HealDecision;
        public RageDamageResponse OnPlayerDamaged(RageContext context, RageDamageEvent damage) => DamageResponse;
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
        bool manual = false,
        bool maxChanged = false) =>
        new(health, maxHealth, fractured, blue, stacks, enhancing, manual, maxChanged);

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

        machine.Update(Ctx(health: 1, maxHealth: 1, fractured: false, blue: false, maxChanged: true), 0);

        Assert.Equal(RageMode.SuperRage, machine.Current);
    }

    [Fact]
    public void SuperRage_BlockedByFracturedMask()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior());
        machine.Update(Ctx(health: 1), 0);

        machine.Update(Ctx(health: 1, maxHealth: 1, fractured: true, blue: false, maxChanged: true), 0);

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
    public void ResetPolicy_SurvivesWhenBehaviorAllows()
    {
        var behavior = new RecordingBehavior { ShouldResetOnResult = false };
        var machine = new RageStateMachine(behavior);
        machine.Update(Ctx(health: 1), 0);

        machine.Reset(ResetReason.CrestSwitch);

        Assert.Equal(RageMode.Rage, machine.Current);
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

    [Fact]
    public void SuperRage_TimerExpires_Exits()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior(superRageDurationSeconds: 10.0));
        machine.Update(Ctx(health: 1), 0);
        machine.Update(Ctx(health: 1, maxHealth: 1, maxChanged: true), 0);
        Assert.Equal(RageMode.SuperRage, machine.Current);

        machine.Update(Ctx(health: 1), 9.9);
        Assert.Equal(RageMode.SuperRage, machine.Current);

        machine.Update(Ctx(health: 1), 0.2);
        Assert.Equal(RageMode.None, machine.Current);
    }

    [Fact]
    public void SuperRage_TimerExpiry_DoesNotImmediatelyReenter()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior(superRageDurationSeconds: 10.0));
        machine.Update(Ctx(health: 1), 0);
        machine.Update(Ctx(health: 1, maxHealth: 1, maxChanged: true), 0);
        Assert.Equal(RageMode.SuperRage, machine.Current);

        machine.Update(Ctx(health: 1), 10.1);
        Assert.Equal(RageMode.None, machine.Current);

        machine.Update(Ctx(health: 1), 0);

        Assert.Equal(RageMode.Rage, machine.Current);
    }

    [Fact]
    public void SuperRage_AfterExpiry_ManualRequest_Reenters()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior(superRageDurationSeconds: 10.0));
        machine.Update(Ctx(health: 1, maxHealth: 1), 0);
        machine.Update(Ctx(health: 1, maxHealth: 1, maxChanged: true), 0);
        Assert.Equal(RageMode.SuperRage, machine.Current);

        machine.Update(Ctx(health: 1, maxHealth: 1), 10.1);
        Assert.Equal(RageMode.None, machine.Current);

        machine.Update(Ctx(health: 1, maxHealth: 1), 0); // 回到普通亡怒（自动重进被抑制）
        Assert.Equal(RageMode.Rage, machine.Current);

        machine.Update(Ctx(health: 1, maxHealth: 1, manual: true), 0);

        Assert.Equal(RageMode.SuperRage, machine.Current);
    }

    [Fact]
    public void SuperRage_AttackCount_ReachesBonus()
    {
        var bonuses = new List<int>();
        var behavior = new RecordingBehavior { AttacksPerBonusValue = 2 };
        var machine = new RageStateMachine(behavior);
        machine.BonusReached += bonuses.Add;
        machine.Update(Ctx(health: 1), 0);
        machine.Update(Ctx(health: 1, maxHealth: 1, maxChanged: true), 0);

        machine.OnAttackResolved(Ctx(health: 1));
        Assert.Equal(0, machine.BonusCount);

        machine.OnAttackResolved(Ctx(health: 1));

        Assert.Equal(2, machine.AttackCount);
        Assert.Equal(1, machine.BonusCount);
        Assert.Equal(new[] { 1 }, bonuses);
    }

    [Fact]
    public void HealRequest_RefreshesSuperRageTimer()
    {
        var behavior = new RecordingBehavior
        {
            HealDecision = RageHealDecision.RefreshSuperRage,
            Duration = 10.0,
        };
        var machine = new RageStateMachine(behavior);
        machine.Update(Ctx(health: 1), 0);
        machine.Update(Ctx(health: 1, maxHealth: 1, maxChanged: true), 5.0);

        var decision = machine.HandleHealRequest(
            Ctx(health: 1),
            new RageHealRequest(1, "test.heal"));

        Assert.Equal(RageHealDecision.RefreshSuperRage, decision);
        Assert.Equal(10.0, machine.RemainingSeconds);
    }

    [Fact]
    public void Damage_ResetProgress_KeepsSuperRage()
    {
        var behavior = new RecordingBehavior
        {
            AttacksPerBonusValue = 2,
            DamageResponse = RageDamageResponse.ResetProgress,
        };
        var machine = new RageStateMachine(behavior);
        machine.Update(Ctx(health: 1), 0);
        machine.Update(Ctx(health: 1, maxHealth: 1, maxChanged: true), 0);
        machine.OnAttackResolved(Ctx(health: 1));
        machine.OnAttackResolved(Ctx(health: 1));
        Assert.Equal(1, machine.BonusCount);

        machine.HandlePlayerDamaged(Ctx(health: 1), new RageDamageEvent(1, "hazard.spikes"));

        Assert.Equal(RageMode.SuperRage, machine.Current);
        Assert.Equal(0, machine.AttackCount);
        Assert.Equal(0, machine.BonusCount);
    }

    [Fact]
    public void AutoSuperRage_RequiresMaxHealthChange()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior());
        machine.Update(Ctx(health: 1), 0);
        Assert.Equal(RageMode.Rage, machine.Current);

        machine.Update(Ctx(health: 1), 0);

        Assert.Equal(RageMode.Rage, machine.Current);
    }

    [Fact]
    public void AutoSuperRage_OnMaxHealthChangeToOne()
    {
        var machine = new RageStateMachine(new DefaultRageBehavior());
        machine.Update(Ctx(health: 1, maxHealth: 5), 0);
        machine.Update(Ctx(health: 1, maxHealth: 1, maxChanged: true), 0);

        Assert.Equal(RageMode.SuperRage, machine.Current);
    }
}
