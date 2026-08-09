using CrestsEvolve.Core.Time;

namespace CrestsEvolve.Core.Tests;

internal sealed class FakeClock : IClock
{
    public double Now { get; set; }

    public void Advance(double seconds) => Now += seconds;
}
