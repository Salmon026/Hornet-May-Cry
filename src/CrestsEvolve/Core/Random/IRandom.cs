namespace CrestsEvolve.Core.Random;

/// <summary>
/// 可注入的随机源：Core 不直接依赖 UnityEngine.Random，测试可注入固定序列。
/// </summary>
public interface IRandom
{
    double NextDouble();
}
