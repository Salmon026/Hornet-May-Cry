using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.Features.Rage;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class RageBehaviorGateTests
{
    private static RageContext Ctx(int health = 1) =>
        Ctx(health, 5);

    private static RageContext Ctx(int health, int maxHealth, bool fractured = false, bool blue = false) =>
        new(health, maxHealth, fractured, blue, 0, false, false);

    [Theory]
    [InlineData("hunter")]
    [InlineData("reaper")]
    [InlineData("wanderer")]
    [InlineData("beast")]
    [InlineData("witch")]
    [InlineData("toolmaster")]
    [InlineData("spell")]
    public void GateClosed_BlocksEnter(string crestId)
    {
        IRageBehavior behavior = crestId switch
        {
            "hunter" => new HunterRageBehavior(HunterBalanceOptions.Defaults, () => false),
            "reaper" => new ReaperRageBehavior(() => false),
            "wanderer" => new WandererRageBehavior(() => false),
            "beast" => new BeastRageBehavior(() => false),
            "witch" => new WitchRageBehavior(() => false),
            "toolmaster" => new ArchitectRageBehavior(() => false),
            "spell" => new ShamanRageBehavior(() => false),
            _ => throw new System.ArgumentOutOfRangeException(nameof(crestId)),
        };

        Assert.False(behavior.CanEnterRage(Ctx()));
    }

    [Fact]
    public void DefaultBehavior_GateClosed_BlocksEnter()
    {
        var gateOpen = false;
        var behavior = new DefaultRageBehavior(gateActive: () => gateOpen);

        Assert.False(behavior.CanEnterRage(Ctx()));
        Assert.False(behavior.CanEnterSuperRage(Ctx(health: 1, maxHealth: 1)));
        Assert.False(behavior.CanManualSuperRage(Ctx(health: 1, maxHealth: 1)));

        gateOpen = true;

        Assert.True(behavior.CanEnterRage(Ctx()));
        Assert.True(behavior.CanEnterSuperRage(Ctx(health: 1, maxHealth: 1)));
        Assert.True(behavior.CanManualSuperRage(Ctx(health: 1, maxHealth: 1)));
    }

    [Theory]
    [InlineData("hunter")]
    [InlineData("reaper")]
    [InlineData("wanderer")]
    [InlineData("beast")]
    [InlineData("witch")]
    [InlineData("toolmaster")]
    [InlineData("spell")]
    public void GateOpen_OneMask_Enters(string crestId)
    {
        IRageBehavior behavior = crestId switch
        {
            "hunter" => new HunterRageBehavior(HunterBalanceOptions.Defaults, () => true),
            "reaper" => new ReaperRageBehavior(() => true),
            "wanderer" => new WandererRageBehavior(() => true),
            "beast" => new BeastRageBehavior(() => true),
            "witch" => new WitchRageBehavior(() => true),
            "toolmaster" => new ArchitectRageBehavior(() => true),
            "spell" => new ShamanRageBehavior(() => true),
            _ => throw new System.ArgumentOutOfRangeException(nameof(crestId)),
        };

        Assert.True(behavior.CanEnterRage(Ctx()));
    }

    [Theory]
    [InlineData("hunter")]
    [InlineData("reaper")]
    [InlineData("wanderer")]
    [InlineData("beast")]
    [InlineData("witch")]
    [InlineData("toolmaster")]
    [InlineData("spell")]
    public void HealedAboveOne_Exits(string crestId)
    {
        IRageBehavior behavior = crestId switch
        {
            "hunter" => new HunterRageBehavior(HunterBalanceOptions.Defaults, () => true),
            "reaper" => new ReaperRageBehavior(() => true),
            "wanderer" => new WandererRageBehavior(() => true),
            "beast" => new BeastRageBehavior(() => true),
            "witch" => new WitchRageBehavior(() => true),
            "toolmaster" => new ArchitectRageBehavior(() => true),
            "spell" => new ShamanRageBehavior(() => true),
            _ => throw new System.ArgumentOutOfRangeException(nameof(crestId)),
        };

        Assert.True(behavior.ShouldExit(Ctx(health: 2)));
    }

    [Fact]
    public void GateCloses_Exits()
    {
        var closed = true;
        var behavior = new WandererRageBehavior(() => closed);
        Assert.True(behavior.CanEnterRage(Ctx()));

        closed = false;

        Assert.True(behavior.ShouldExit(Ctx()));
    }

    [Fact]
    public void NonPlusBehaviors_DoNotAutoEnterSuperRage()
    {
        Assert.False(new BeastRageBehavior(() => true).CanEnterSuperRage(Ctx()));
        Assert.False(new WitchRageBehavior(() => true).CanEnterSuperRage(Ctx()));
        Assert.False(new ArchitectRageBehavior(() => true).CanEnterSuperRage(Ctx()));
        Assert.False(new ShamanRageBehavior(() => true).CanEnterSuperRage(Ctx()));
    }

    [Theory]
    [InlineData("hunter")]
    [InlineData("reaper")]
    [InlineData("wanderer")]
    [InlineData("witch")]
    [InlineData("toolmaster")]
    [InlineData("spell")]
    public void PlusBehaviors_SuperRageRequiresGeneralRules(string crestId)
    {
        IRageBehavior behavior = crestId switch
        {
            "hunter" => new HunterRageBehavior(HunterBalanceOptions.Defaults, () => true),
            "reaper" => new ReaperRageBehavior(() => true),
            "wanderer" => new WandererRageBehavior(() => true),
            "witch" => new WitchRageBehavior(() => true),
            "toolmaster" => new ArchitectRageBehavior(() => true),
            "spell" => new ShamanRageBehavior(() => true),
            _ => throw new System.ArgumentOutOfRangeException(nameof(crestId)),
        };

        // 一格血但上限非一格：只进亡怒，不自动进超级亡怒。
        Assert.False(behavior.CanEnterSuperRage(Ctx(health: 1, maxHealth: 5)));
        // 一格血 + 上限一格：进入。
        Assert.True(behavior.CanEnterSuperRage(Ctx(health: 1, maxHealth: 1)));
        // 有碎面甲或蓝血：拒绝。
        Assert.False(behavior.CanEnterSuperRage(Ctx(health: 1, maxHealth: 1, fractured: true)));
        Assert.False(behavior.CanEnterSuperRage(Ctx(health: 1, maxHealth: 1, blue: true)));
        // 门关闭：拒绝。
        Assert.False(closedBehavior(crestId).CanEnterSuperRage(Ctx(health: 1, maxHealth: 1)));
    }

    private static IRageBehavior closedBehavior(string crestId) => crestId switch
    {
        "hunter" => new HunterRageBehavior(HunterBalanceOptions.Defaults, () => false),
        "reaper" => new ReaperRageBehavior(() => false),
        "wanderer" => new WandererRageBehavior(() => false),
        "witch" => new WitchRageBehavior(() => false),
        "toolmaster" => new ArchitectRageBehavior(() => false),
        "spell" => new ShamanRageBehavior(() => false),
        _ => throw new System.ArgumentOutOfRangeException(nameof(crestId)),
    };

    [Fact]
    public void Beast_ManualSuperRage_RequiresFracturedMask()
    {
        var behavior = new BeastRageBehavior(() => true);

        Assert.False(behavior.CanEnterSuperRage(Ctx(health: 1, maxHealth: 1)));
        Assert.False(behavior.CanManualSuperRage(Ctx(health: 1, maxHealth: 1)));
        Assert.True(behavior.CanManualSuperRage(Ctx(health: 1, maxHealth: 1, fractured: true)));
        Assert.False(new BeastRageBehavior(() => false).CanManualSuperRage(Ctx(health: 1, maxHealth: 1, fractured: true)));
        Assert.False(behavior.CanManualSuperRage(Ctx(health: 2, maxHealth: 1, fractured: true)));
    }

    [Fact]
    public void Witch_ManualSuperRage_RejectsFracturedMask()
    {
        var behavior = new WitchRageBehavior(() => true);

        Assert.True(behavior.CanManualSuperRage(Ctx(health: 1, maxHealth: 1)));
        Assert.False(behavior.CanManualSuperRage(Ctx(health: 1, maxHealth: 1, fractured: true)));
    }

    [Fact]
    public void HealDecision_MatchesXlsx()
    {
        var heal = new RageHealRequest(1, "bind");
        var ctx = Ctx(health: 1, maxHealth: 1);

        Assert.Equal(RageHealDecision.RefreshSuperRage, new HunterRageBehavior(HunterBalanceOptions.Defaults, () => true).HandleHealRequest(ctx, heal));
        Assert.Equal(RageHealDecision.RefreshSuperRage, new WandererRageBehavior(() => true).HandleHealRequest(ctx, heal));
        Assert.Equal(RageHealDecision.Allow, new ReaperRageBehavior(() => true).HandleHealRequest(ctx, heal));
        Assert.Equal(RageHealDecision.Consume, new BeastRageBehavior(() => true).HandleHealRequest(ctx, heal));
        Assert.Equal(RageHealDecision.Consume, new WitchRageBehavior(() => true).HandleHealRequest(ctx, heal));
        Assert.Equal(RageHealDecision.Allow, new ArchitectRageBehavior(() => true).HandleHealRequest(ctx, heal));
        Assert.Equal(RageHealDecision.Allow, new ShamanRageBehavior(() => true).HandleHealRequest(ctx, heal));
    }

    [Fact]
    public void PlusBehaviors_DamageKeepsStack()
    {
        var damage = new RageDamageEvent(1, "hazard.spikes");
        var ctx = Ctx(health: 1, maxHealth: 1);

        Assert.Equal(RageDamageResponse.Keep, new HunterRageBehavior(HunterBalanceOptions.Defaults, () => true).OnPlayerDamaged(ctx, damage));
        Assert.Equal(RageDamageResponse.Keep, new WandererRageBehavior(() => true).OnPlayerDamaged(ctx, damage));
        Assert.Equal(RageDamageResponse.Keep, new ReaperRageBehavior(() => true).OnPlayerDamaged(ctx, damage));
        Assert.Equal(RageDamageResponse.Keep, new BeastRageBehavior(() => true).OnPlayerDamaged(ctx, damage));
        Assert.Equal(RageDamageResponse.Keep, new WitchRageBehavior(() => true).OnPlayerDamaged(ctx, damage));
        Assert.Equal(RageDamageResponse.Keep, new ArchitectRageBehavior(() => true).OnPlayerDamaged(ctx, damage));
        Assert.Equal(RageDamageResponse.Keep, new ShamanRageBehavior(() => true).OnPlayerDamaged(ctx, damage));
    }
}
