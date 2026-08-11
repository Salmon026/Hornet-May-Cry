using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 女巫被动补丁与纯逻辑驱动之间的静态桥。默认惰性值保证未接线时按原版运行。
/// </summary>
public static class WitchPassiveBridge
{
    public static Func<bool> IsGraspCharged { get; set; } = () => false;

    /// <summary>不灭之握当前层数（>0 时下劈 ×1.5）。</summary>
    public static Func<int> GraspLayers { get; set; } = () => 0;

    /// <summary>余震休眠代码保留用（当前不接线，默认 0）。</summary>
    public static Func<int> AftershockLayers { get; set; } = () => 0;

    public static Func<bool> IsBindChainActive { get; set; } = () => false;

    /// <summary>余震休眠代码保留用（当前不接线，默认 null）。</summary>
    public static Action? AcquireDashInvulnerability { get; set; }
}
