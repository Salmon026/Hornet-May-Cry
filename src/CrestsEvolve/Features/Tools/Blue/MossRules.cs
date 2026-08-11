using System;

namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// 德鲁伊之眼/双瞳丝球规则（纯逻辑）。
/// 每击丝球数 = 配置数量（L2/L3）或原版基础量（L1）；第二次受击把该数量转化为丝线。
/// </summary>
public static class MossRules
{
    public static int PerHitSpools(int configuredPerHit, int baseSilk) =>
        configuredPerHit > 0 ? configuredPerHit : baseSilk;

    public static int WhiteDirectSilk(int configuredWhite) =>
        Math.Max(0, configuredWhite);
}
