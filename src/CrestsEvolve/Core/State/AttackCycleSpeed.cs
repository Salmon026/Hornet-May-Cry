namespace CrestsEvolve.Core.State;

/// <summary>
/// 漫步者攻速模型：整体攻击周期提速，时间乘数 = 1 / (1 + perLayer * layers)。
/// 层数越多收益越平滑，不会把时间推到 0。
/// </summary>
public static class AttackCycleSpeed
{
    public const double DefaultPerLayer = 0.06;

    public static double TimeFactor(int layers, double perLayer = DefaultPerLayer)
    {
        if (layers <= 0) return 1.0;
        if (perLayer <= 0) return 1.0;
        return 1.0 / (1.0 + perLayer * layers);
    }
}
