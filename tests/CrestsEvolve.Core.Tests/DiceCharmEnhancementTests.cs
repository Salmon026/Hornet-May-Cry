using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Charms;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Random;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class DiceCharmEnhancementTests
{
    private sealed class FixedRandom : IRandom
    {
        public double Value { get; set; }
        public double NextDouble() => Value;
    }

    private static AttackEvent Attack() =>
        new(1, 2, 3, AttackKind.Normal, "test", 10);

    private static DiceCharmEnhancement Create(
        Func<int> level,
        Func<bool> enhanced,
        DamagePipeline pipeline,
        IRandom random,
        HunterBalanceOptions? balance = null) =>
        new(level, enhanced, balance ?? HunterBalanceOptions.Defaults, pipeline, random);

    [Fact]
    public void Apply_PipelineEvaluate_CritsWhenRandomLands()
    {
        var pipeline = new DamagePipeline();
        var random = new FixedRandom { Value = 0.0 };
        var dice = Create(() => 1, () => false, pipeline, random);
        dice.Apply(new CharmEnhancementContext());

        var result = pipeline.Evaluate(Attack());

        Assert.True(result.IsCritical);
        dice.Revert(new CharmEnhancementContext());
    }

    [Fact]
    public void Revert_UnregistersModifier()
    {
        var pipeline = new DamagePipeline();
        var random = new FixedRandom { Value = 0.0 };
        var dice = Create(() => 1, () => false, pipeline, random);
        var context = new CharmEnhancementContext();
        dice.Apply(context);
        dice.Revert(context);

        var result = pipeline.Evaluate(Attack());

        Assert.False(result.IsCritical);
    }

    [Theory]
    [InlineData(1, 0.03)]
    [InlineData(2, 0.05)]
    [InlineData(3, 0.07)]
    public void Chance_BaseByLevel(int level, double expectedChance)
    {
        var pipeline = new DamagePipeline();
        var random = new FixedRandom { Value = expectedChance + 0.001 };
        var dice = Create(() => level, () => false, pipeline, random);
        var context = new CharmEnhancementContext();
        dice.Apply(context);

        var result = pipeline.Evaluate(Attack()); // random 高于 chance → 不暴击
        Assert.False(result.IsCritical);

        random.Value = expectedChance - 0.0001;
        result = pipeline.Evaluate(Attack());
        Assert.True(result.IsCritical);
        dice.Revert(context);
    }

    [Theory]
    [InlineData(1, 0.04)]
    [InlineData(3, 0.09)]
    public void Chance_EnhancedAddsBonus(int level, double expectedChance)
    {
        var pipeline = new DamagePipeline();
        var random = new FixedRandom { Value = expectedChance + 0.001 };
        var dice = Create(() => level, () => true, pipeline, random);
        var context = new CharmEnhancementContext();
        dice.Apply(context);

        var result = pipeline.Evaluate(Attack()); // random 高于 chance → 不暴击
        Assert.False(result.IsCritical);

        random.Value = expectedChance - 0.0001;
        result = pipeline.Evaluate(Attack());
        Assert.True(result.IsCritical);
        dice.Revert(context);
    }

    [Fact]
    public void Chance_IsClampedToSafetyMax()
    {
        var balance = HunterBalanceOptions.Defaults with { DiceCritChanceL3 = 0.99, EnhancedDiceCritBonusL2 = 0.5 };
        var pipeline = new DamagePipeline();
        var random = new FixedRandom { Value = 0.999999 };
        var dice = Create(() => 3, () => true, pipeline, random, balance);
        var context = new CharmEnhancementContext();
        dice.Apply(context);

        var result = pipeline.Evaluate(Attack());
        Assert.True(result.IsCritical);
        dice.Revert(context);
    }
}
