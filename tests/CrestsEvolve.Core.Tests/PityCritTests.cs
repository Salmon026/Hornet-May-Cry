using CrestsEvolve.Core.Combat;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class PityCritTests
{
    [Fact]
    public void Counter_GuaranteesAtThreshold()
    {
        var counter = new PityCritCounter();
        counter.Record(false);
        counter.Record(false);

        Assert.True(counter.ShouldGuarantee(2));
        Assert.True(counter.ShouldGuarantee(3));
        Assert.False(counter.ShouldGuarantee(4));
    }

    [Fact]
    public void Counter_Crit_ResetsStreak()
    {
        var counter = new PityCritCounter();
        counter.Record(false);
        counter.Record(false);

        counter.Record(true);

        Assert.False(counter.ShouldGuarantee(2));
    }

    [Fact]
    public void Modifier_GuaranteesCrit_WhenThresholdReached()
    {
        var counter = new PityCritCounter();
        counter.Record(false);
        counter.Record(false);
        var pipeline = new DamagePipeline();
        pipeline.Register(new PityCritModifier("pity", 500, counter, 3));

        var result = pipeline.Evaluate(new AttackEvent(1, 2, 3, AttackKind.Normal, "test", 10));

        Assert.True(result.IsCritical);
    }

    [Fact]
    public void Modifier_DoesNotForceCrit_BelowThreshold()
    {
        var counter = new PityCritCounter();
        var pipeline = new DamagePipeline();
        pipeline.Register(new PityCritModifier("pity", 500, counter, 3));

        var result = pipeline.Evaluate(new AttackEvent(1, 2, 3, AttackKind.Normal, "test", 10));

        Assert.False(result.IsCritical);
    }
}
