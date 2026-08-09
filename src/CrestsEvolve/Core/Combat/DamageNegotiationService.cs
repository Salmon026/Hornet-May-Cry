using System;
using System.Collections.Generic;
using System.Linq;

namespace CrestsEvolve.Core.Combat;

public enum DamageVerdict
{
    Allow,
    Cancel,
    AbsorbWithSilk,
}

/// <summary>
/// 受伤前裁决结果：Prefix 层据此取消原伤害、改写剩余伤害或扣丝线。
/// </summary>
public sealed record DamageDecision(
    DamageVerdict Verdict,
    int RemainingMaskDamage,
    int SilkToSpend,
    string? Reason,
    bool ExitsEnhancement);

public interface IDamageNegotiator
{
    string Id { get; }
    int Priority { get; }
    DamageDecision Evaluate(int incomingMaskDamage, string sourceTag);
}

/// <summary>
/// 受伤前统一裁决通道：无敌/丝线护盾/骰子无敌等按优先级注册。
/// 第一个 Cancel 即终止；Absorb 会累计扣丝并减少剩余伤害。
/// </summary>
public sealed class DamageNegotiationService
{
    private readonly List<IDamageNegotiator> _negotiators = new();

    public void Register(IDamageNegotiator negotiator)
    {
        if (negotiator is null) throw new ArgumentNullException(nameof(negotiator));
        if (_negotiators.Any(x => x.Id == negotiator.Id))
            throw new InvalidOperationException($"Damage negotiator already registered: {negotiator.Id}");
        _negotiators.Add(negotiator);
        _negotiators.Sort((a, b) => b.Priority.CompareTo(a.Priority));
    }

    public DamageDecision Negotiate(int incomingMaskDamage, string sourceTag)
    {
        if (incomingMaskDamage <= 0) return new DamageDecision(DamageVerdict.Cancel, 0, 0, "no-damage", false);

        int remaining = incomingMaskDamage;
        int silkToSpend = 0;
        string? reason = null;
        bool exitsEnhancement = false;

        foreach (var negotiator in _negotiators)
        {
            var decision = negotiator.Evaluate(remaining, sourceTag);
            if (decision.Verdict == DamageVerdict.Cancel && decision.RemainingMaskDamage == 0)
            {
                return new DamageDecision(DamageVerdict.Cancel, 0, silkToSpend, decision.Reason ?? negotiator.Id, exitsEnhancement);
            }

            remaining = Math.Max(0, decision.RemainingMaskDamage);
            silkToSpend += Math.Max(0, decision.SilkToSpend);
            exitsEnhancement |= decision.ExitsEnhancement;
            if (decision.Reason != null) reason = decision.Reason;

            if (remaining == 0) break;
        }

        if (remaining == 0)
        {
            return new DamageDecision(
                silkToSpend > 0 ? DamageVerdict.AbsorbWithSilk : DamageVerdict.Cancel,
                0,
                silkToSpend,
                reason,
                exitsEnhancement);
        }

        return new DamageDecision(DamageVerdict.Allow, remaining, silkToSpend, reason, exitsEnhancement);
    }
}
