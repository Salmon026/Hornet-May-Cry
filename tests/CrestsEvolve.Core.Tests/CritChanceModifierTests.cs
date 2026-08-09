using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Random;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class CritChanceModifierTests
{
    private sealed class FixedRandom : IRandom
    {
        public double Value { get; set; }
        public double NextDouble() => Value;
    }

    private static DamagePipeline Pipeline(double randomValue, double chance) =>
        PipelineWith(new FixedRandom { Value = randomValue }, chance);

    private static DamagePipeline PipelineWith(IRandom random, double chance)
    {
        var pipeline = new DamagePipeline();
        pipeline.Register(new CritChanceModifier("crit", 100, () => chance, random));
        return pipeline;
    }

    private static AttackEvent Attack() =>
        new(1, 2, 3, AttackKind.Normal, "test", 10);

    [Fact]
    public void ZeroChance_NeverCrits()
    {
        var pipeline = Pipeline(0.0, 0.0);

        Assert.False(pipeline.Evaluate(Attack()).IsCritical);
    }

    [Fact]
    public void RandomBelowChance_Crits()
    {
        var pipeline = Pipeline(0.01, 0.05);

        Assert.True(pipeline.Evaluate(Attack()).IsCritical);
    }

    [Fact]
    public void RandomAboveChance_NoCrit()
    {
        var pipeline = Pipeline(0.99, 0.05);

        Assert.False(pipeline.Evaluate(Attack()).IsCritical);
    }

    [Fact]
    public void AlreadyCritical_NoSecondRoll()
    {
        var pipeline = new DamagePipeline();
        var random = new FixedRandom { Value = 0.99 };
        pipeline.Register(new Modifier("already-crit", 50, c => c.IsCritical = true));
        pipeline.Register(new CritChanceModifier("crit", 100, () => 1.0, random));

        var result = pipeline.Evaluate(Attack());

        Assert.True(result.IsCritical);
    }

    private sealed class Modifier : IDamageModifier
    {
        private readonly Action<DamageContext> _apply;
        public Modifier(string id, int order, Action<DamageContext> apply)
        {
            Id = id;
            Order = order;
            _apply = apply;
        }

        public string Id { get; }
        public int Order { get; }
        public bool Applies(DamageContext context) => true;
        public void Apply(DamageContext context) => _apply(context);
    }
}
