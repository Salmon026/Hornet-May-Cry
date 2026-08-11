using System;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;

namespace CrestsEvolve.Features.Rage;

/// <summary>
/// 野兽普通亡怒（BEA-020）：一格面具自动进入“不能回血的强化状态”，左上角 UI 不闪动；
/// 再按治疗键进入正常攻击回血强化。原版 Warrior 狂暴的激活/锁血/解锁由 BeastRageDriver 执行。
/// “血量上限为1时双状态叠加、10秒”属于亡怒plus，不在本行为内。
/// </summary>
public sealed class BeastRageBehavior : IRageBehavior
{
    private readonly Func<bool> _gateActive;

    public BeastRageBehavior(Func<bool>? gateActive = null) =>
        _gateActive = gateActive ?? (() => true);

    public string CrestId => "warrior"; // E1：游戏真实纹章 ID（Gameplay.WarriorCrest.name / PassiveCrestIds）

    public bool CanEnterRage(RageContext context) =>
        RageRules.IsOneMask(context) && _gateActive();

    public bool CanEnterSuperRage(RageContext context) => false; // 野兽无自动进入（需碎面甲，与通用自动规则互斥）
    public bool CanManualSuperRage(RageContext context) =>
        _gateActive() && RageRules.IsOneMask(context) && context.HasFracturedMask; // BEA-022（xlsx：碎面甲装备且未破损）

    public bool ShouldExit(RageContext context) =>
        !RageRules.IsOneMask(context) || !_gateActive();

    public bool ShouldResetOn(ResetReason reason) => true;

    public double SuperRageDurationSeconds => 10.0;
    public int AttacksPerBonus => 6;

    public RageHealDecision HandleHealRequest(RageContext context, RageHealRequest heal) =>
        RageHealDecision.Allow; // 2026-08-12 用户确认移除 3:1 碎面甲修复转换，超级亡怒治疗恢复正常流程

    public RageDamageResponse OnPlayerDamaged(RageContext context, RageDamageEvent damage) =>
        RageDamageResponse.Keep;

    public void OnEnterRage(RageContext context) { }
    public void OnEnterSuperRage(RageContext context) { }
    public void OnExit(RageMode previous, RageContext context) { }
    public void Tick(double deltaSeconds, RageContext context) { }
}
