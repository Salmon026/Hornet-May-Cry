using CrestsEvolve.Core.Random;

namespace CrestsEvolve.GameInterop;

public sealed class UnityRandom : IRandom
{
    public double NextDouble() => UnityEngine.Random.value;
}
