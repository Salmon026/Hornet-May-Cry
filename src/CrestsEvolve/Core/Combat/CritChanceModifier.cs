using System;
using CrestsEvolve.Core.Random;

namespace CrestsEvolve.Core.Combat;

/// <summary>
/// 按注入的随机源与暴击率提供器判定暴击的修饰器（可测试）。
/// </summary>
public sealed class CritChanceModifier : IDamageModifier
{
    private readonly Func<double> _chanceProvider;
    private readonly IRandom _random;

    public CritChanceModifier(string id, int order, Func<double> chanceProvider, IRandom random)
    {
        Id = id;
        Order = order;
        _chanceProvider = chanceProvider ?? throw new ArgumentNullException(nameof(chanceProvider));
        _random = random ?? throw new ArgumentNullException(nameof(random));
    }

    public string Id { get; }
    public int Order { get; }

    public bool Applies(DamageContext context) =>
        !context.IsCritical && _chanceProvider() > 0;

    public void Apply(DamageContext context)
    {
        var chance = Math.Clamp(_chanceProvider(), 0.0, 1.0);
        if (_random.NextDouble() < chance) context.IsCritical = true;
    }
}
