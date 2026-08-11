using System;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Tools;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

public interface IGameApi : IDisposable
{
    string CurrentCrestId { get; }
    int CurrentSilk { get; }
    int CurrentHealth { get; }
    int MaxHealth { get; }
    bool TryHeal(int amount, string reason);
    bool TrySpendSilk(int amount, string reason);
    void AddSilk(int amount, string reason);
    void AddShards(int amount, string reason);
    void AddBlueHealth(int amount, string reason);
    void SetBlueHealth(int amount, string reason);
    void ClearBlueHealth(string reason);
    /// <summary>
    /// 让原版蓝血 HUD 与当前 healthBlue 重新同步（换纹章/直接写血后调用）。
    /// targetCount 为空时使用当前 healthBlue；目标超过原版 9 格上限时只重建 9 格显示。
    /// </summary>
    void RefreshBlueHealthHud(int? targetCount, string reason);
    void SetTemporaryCharmLevelOffset(int offset, string source);

    /// <summary>
    /// 临时血量上限投影：传入 1 等正值时把 PlayerData.maxHealth 改为该值并缓存原值；
    /// 传 null 恢复原值。只做运行时投影，退出/死亡/坐椅时必须恢复，避免写入存档。
    /// </summary>
    void SetTemporaryMaxHealth(int? maxHealth);

    IDisposable AcquireInvulnerability(string source, double maxDurationSeconds);
    bool TryInvokeVanillaAction(string bindingId);
    void SpawnAdditionalDamage(AdditionalDamageCommand command);
    bool SpawnPlayerExplosion(double damage, string sourceTag, float radius);

    /// <summary>在指定世界坐标生成玩家燃爆（REA-024 暴击燃爆用）。</summary>
    bool SpawnPlayerExplosionAt(double damage, string sourceTag, float radius, Vector3 position);

    /// <summary>
    /// 按工具 ID 解析游戏内的颜色类型（ToolItemType -> ToolColorKind）。
    /// 找不到或版本不兼容时返回 false，调用方应回退为 Skill/未知并降级。
    /// </summary>
    bool TryGetToolColor(string toolId, out ToolColorKind color);
}
