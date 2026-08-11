using System;

namespace CrestsEvolve.Core.State;

/// <summary>
/// 漫游者强化状态（纯逻辑）：连击达到上限时 IsEnhanced=true。
/// 静态 Current 用于 GameInterop 补丁桥接（游戏内单实例）。
/// </summary>
public sealed class WandererEnhancementState
{
    public static WandererEnhancementState? Current { get; private set; }

    public bool IsEnhanced { get; private set; }

    public event Action<bool>? Changed;

    public WandererEnhancementState(bool registerAsCurrent = true)
    {
        if (registerAsCurrent) Current = this;
    }

    public void Set(bool enhanced)
    {
        if (IsEnhanced == enhanced) return;
        IsEnhanced = enhanced;
        Changed?.Invoke(enhanced);
    }

    public void Dispose()
    {
        if (Current == this) Current = null;
    }
}
