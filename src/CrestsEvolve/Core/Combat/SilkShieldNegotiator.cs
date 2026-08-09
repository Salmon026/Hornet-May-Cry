using System;

namespace CrestsEvolve.Core.Combat;

/// <summary>
/// 丝线护盾协商器（MOT-002/003 暂定语义）：足额丝线吸收不退出，不足扣血退出。
/// IsActive 由纹章模块控制（纯横向阶段默认 false）。
/// </summary>
public sealed class SilkShieldNegotiator : IDamageNegotiator
{
    private readonly SilkShieldPolicy _policy;
    private readonly Func<bool> _isActive;
    private readonly Func<int> _currentSilk;
    private readonly Func<int> _silkPerMask;

    public SilkShieldNegotiator(
        string id,
        int priority,
        SilkShieldPolicy policy,
        Func<bool> isActive,
        Func<int> currentSilk,
        Func<int> silkPerMask)
    {
        Id = id;
        Priority = priority;
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));
        _isActive = isActive ?? throw new ArgumentNullException(nameof(isActive));
        _currentSilk = currentSilk ?? throw new ArgumentNullException(nameof(currentSilk));
        _silkPerMask = silkPerMask ?? throw new ArgumentNullException(nameof(silkPerMask));
    }

    public string Id { get; }
    public int Priority { get; }

    public DamageDecision Evaluate(int incomingMaskDamage, string sourceTag)
    {
        if (!_isActive()) return new DamageDecision(DamageVerdict.Allow, incomingMaskDamage, 0, null, false);

        var result = _policy.Resolve(incomingMaskDamage, _currentSilk(), _silkPerMask());
        return new DamageDecision(
            result.RemainingMaskDamage > 0 ? DamageVerdict.Allow : DamageVerdict.AbsorbWithSilk,
            result.RemainingMaskDamage,
            result.SilkSpent,
            "silk-shield",
            result.ShouldExitEnhancement);
    }
}
