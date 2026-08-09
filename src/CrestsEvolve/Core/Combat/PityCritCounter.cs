namespace CrestsEvolve.Core.Combat;

/// <summary>
/// 保底暴击计数器：连续非暴击达到阈值后，下一次攻击必暴。
/// </summary>
public sealed class PityCritCounter
{
    public int ConsecutiveNonCrits { get; private set; }

    public bool ShouldGuarantee(int threshold) =>
        threshold > 0 && ConsecutiveNonCrits + 1 >= threshold;

    public void Record(bool wasCrit) =>
        ConsecutiveNonCrits = wasCrit ? 0 : ConsecutiveNonCrits + 1;

    public void Reset() => ConsecutiveNonCrits = 0;
}

/// <summary>
/// 保底暴击修饰器：在计数器要求必暴时把攻击标记为暴击。
/// </summary>
public sealed class PityCritModifier : IDamageModifier
{
    private readonly PityCritCounter _counter;
    private readonly int _threshold;

    public PityCritModifier(string id, int order, PityCritCounter counter, int threshold)
    {
        Id = id;
        Order = order;
        _counter = counter;
        _threshold = threshold;
    }

    public string Id { get; }
    public int Order { get; }

    public bool Applies(DamageContext context) =>
        !context.IsCritical && _counter.ShouldGuarantee(_threshold);

    public void Apply(DamageContext context) => context.IsCritical = true;
}
