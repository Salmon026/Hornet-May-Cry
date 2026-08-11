using System;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 被动效果统一接口：功能由被动提供，纹章只作为 <see cref="Gate"/> 的门控条件。
/// 由 PassiveEffects 管理器统一 Start/Tick/Dispose 与门控刷新。
/// </summary>
public interface IPassiveEffect : IDisposable
{
    string Key { get; }

    /// <summary>纹章门控：当前纹章/工具门控不匹配时，本被动不生效并清空临时状态。</summary>
    PassiveGate Gate { get; }

    /// <summary>本被动注册的 HUD 图标（供图标显隐驱动按门控纹章映射）。</summary>
    IReadOnlyList<(string Key, string Owner)> Icons { get; }

    void Start(string currentCrestId);
    void Tick(float deltaSeconds);
}
