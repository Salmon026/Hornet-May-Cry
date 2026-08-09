using CrestsEvolve.Core.Combat;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 把游戏原生 AttackTypes 枚举映射到 Core 的 AttackKind（E1：本机反编译确认，
/// Steam BuildID 22479045）。只做事件分类，不承载任何玩法规则。
/// </summary>
public static class AttackKindMapping
{
    public static AttackKind FromAttackType(AttackTypes attackType) => attackType switch
    {
        AttackTypes.Nail => AttackKind.Normal,
        AttackTypes.Generic => AttackKind.Normal,
        AttackTypes.Spell => AttackKind.Skill,
        AttackTypes.Hunter => AttackKind.Skill,
        AttackTypes.SharpShadow => AttackKind.Dash,
        AttackTypes.NailBeam => AttackKind.Projectile,
        AttackTypes.Heavy => AttackKind.Charge,
        AttackTypes.Explosion => AttackKind.Additional,
        _ => AttackKind.Additional,
    };
}
