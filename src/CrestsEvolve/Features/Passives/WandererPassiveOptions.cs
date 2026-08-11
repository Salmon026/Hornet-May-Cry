namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 漫步者正式被动配置（替换旧的 WandererTest 测试物件配置）。
/// </summary>
public sealed record WandererPassiveOptions(
    bool Enabled,
    int MaxLayers,
    double AttackSpeedPerLayer,
    double RangeMultiplierAtMax,
    double DecayFirstDelaySeconds,
    double DecayIntervalSeconds,
    bool ResetOnHeal,
    bool ResetOnDamage);
