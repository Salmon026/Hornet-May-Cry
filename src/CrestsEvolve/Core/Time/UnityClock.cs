using UnityEngine;
namespace CrestsEvolve.Core.Time;
public sealed class UnityClock : IClock
{
    public double Now => UnityEngine.Time.timeAsDouble;
}
