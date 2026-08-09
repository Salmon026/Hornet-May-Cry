using System;
using CrestsEvolve.Core.State;

namespace CrestsEvolve.Features;

public interface ICrestModule : IDisposable
{
    string CrestId { get; }
    void Activate();
    void Deactivate();
    void Reset(ResetReason reason);
    void Tick();
}
