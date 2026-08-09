using CrestsEvolve.Core.Combat;
using CrestsEvolve.GameInterop;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class AttackKindMappingTests
{
    [Theory]
    [InlineData(AttackTypes.Nail, AttackKind.Normal)]
    [InlineData(AttackTypes.Generic, AttackKind.Normal)]
    [InlineData(AttackTypes.Spell, AttackKind.Skill)]
    [InlineData(AttackTypes.Hunter, AttackKind.Skill)]
    [InlineData(AttackTypes.SharpShadow, AttackKind.Dash)]
    [InlineData(AttackTypes.NailBeam, AttackKind.Projectile)]
    [InlineData(AttackTypes.Heavy, AttackKind.Charge)]
    [InlineData(AttackTypes.Explosion, AttackKind.Additional)]
    public void FromAttackType_MapsKnownTypes(AttackTypes source, AttackKind expected)
    {
        Assert.Equal(expected, AttackKindMapping.FromAttackType(source));
    }

    [Fact]
    public void FromAttackType_UnknownTypes_FallBackToAdditional()
    {
        Assert.Equal(AttackKind.Additional, AttackKindMapping.FromAttackType(AttackTypes.Acid));
        Assert.Equal(AttackKind.Additional, AttackKindMapping.FromAttackType(AttackTypes.Lava));
        Assert.Equal(AttackKind.Additional, AttackKindMapping.FromAttackType(AttackTypes.Spikes));
    }
}
