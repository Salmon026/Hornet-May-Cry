using CrestsEvolve.Core.Combat;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class DamagePipelineTests
{
    private static AttackEvent Attack(double baseDamage = 10, int hitIndex = 0) =>
        new(
            AttackId: 1,
            AttackerInstanceId: 2,
            TargetInstanceId: 3,
            Kind: AttackKind.Normal,
            SourceTag: "test.normal",
            BaseDamage: baseDamage,
            HitIndex: hitIndex);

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

    private sealed class HitIndexModifier : IDamageModifier
    {
        public string Id => "first-hit";
        public int Order => 0;
        public bool Applies(DamageContext context) => context.Attack.HitIndex == 0;
        public void Apply(DamageContext context) => context.Damage += 3;
    }

    [Fact]
    public void Evaluate_AppliesModifiersInOrder_AndRoundsFinalOnce()
    {
        var pipeline = new DamagePipeline();
        pipeline.Register(new Modifier("flat", 1, c => c.Damage += 5));
        pipeline.Register(new Modifier("mult", 2, c => c.Damage *= 1.5));
        pipeline.Register(new Modifier("flat2", 3, c => c.Damage += 3));

        var result = pipeline.Evaluate(Attack());

        Assert.Equal(26, result.FinalDamage);
        Assert.Equal(new[] { "flat", "mult", "flat2" }, result.Audit.Select(x => x.ModifierId));
    }

    [Fact]
    public void Evaluate_Critical_IsAppliedAfterModifiers()
    {
        var pipeline = new DamagePipeline();
        pipeline.Register(new Modifier("crit-on", 1, c =>
        {
            c.Damage += 5;
            c.IsCritical = true;
        }));

        var result = pipeline.Evaluate(Attack());

        Assert.True(result.IsCritical);
        Assert.Equal(30, result.FinalDamage);
        Assert.Equal("critical", result.Audit[^1].ModifierId);
    }

    [Fact]
    public void Evaluate_AdditionalDamage_DoesNotReenterPipeline()
    {
        var pipeline = new DamagePipeline();
        var invoked = 0;
        pipeline.Register(new Modifier("boom", 1, c =>
        {
            invoked++;
            c.AdditionalDamage.Add(new AdditionalDamageCommand(3, 5, "additional.explosion"));
        }));

        var result = pipeline.Evaluate(Attack());

        Assert.Equal(1, invoked);
        var command = Assert.Single(result.AdditionalDamage);
        Assert.Equal(5, command.Damage);
        Assert.False(command.ReenterPipeline);
    }

    [Fact]
    public void Evaluate_FirstHitOnlyModifier_DoesNotAffectSecondHit()
    {
        var pipeline = new DamagePipeline();
        pipeline.Register(new HitIndexModifier());

        var first = pipeline.Evaluate(Attack(hitIndex: 0));
        var second = pipeline.Evaluate(Attack(hitIndex: 1));

        Assert.Equal(13, first.FinalDamage);
        Assert.Equal(10, second.FinalDamage);
    }

    [Fact]
    public void Evaluate_NegativeFinalDamage_ClampsToZero()
    {
        var pipeline = new DamagePipeline();
        pipeline.Register(new Modifier("nuke", 1, c => c.Damage -= 100));

        Assert.Equal(0, pipeline.Evaluate(Attack()).FinalDamage);
    }

    [Fact]
    public void Register_DuplicateId_Throws()
    {
        var pipeline = new DamagePipeline();
        pipeline.Register(new Modifier("x", 1, _ => { }));

        Assert.Throws<InvalidOperationException>(() => pipeline.Register(new Modifier("x", 2, _ => { })));
    }
}
