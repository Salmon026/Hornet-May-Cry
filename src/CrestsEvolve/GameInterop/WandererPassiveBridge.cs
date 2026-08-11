using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// Static bridge between GameInterop patches and the pure Wanderer passive state.
/// Wired once from ModBootstrap; defaults are inert.
/// </summary>
public static class WandererPassiveBridge
{
    public static Func<bool> IsActive { get; set; } = () => false;
    public static Func<int> LayerCount { get; set; } = () => 0;
}
