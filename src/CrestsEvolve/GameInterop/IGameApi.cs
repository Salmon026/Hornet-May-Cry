using System;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Tools;

namespace CrestsEvolve.GameInterop;

public interface IGameApi : IDisposable
{
    string CurrentCrestId { get; }
    int CurrentSilk { get; }
    bool TrySpendSilk(int amount, string reason);
    void AddSilk(int amount, string reason);
    void SetTemporaryCharmLevelOffset(int offset, string source);
    IDisposable AcquireInvulnerability(string source, double maxDurationSeconds);
    bool TryInvokeVanillaAction(string bindingId);
    void SpawnAdditionalDamage(AdditionalDamageCommand command);

    /// <summary>
    /// 按工具 ID 解析游戏内的颜色类型（ToolItemType -> ToolColorKind）。
    /// 找不到或版本不兼容时返回 false，调用方应回退为 Skill/未知并降级。
    /// </summary>
    bool TryGetToolColor(string toolId, out ToolColorKind color);
}
