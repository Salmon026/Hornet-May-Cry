using System;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;

namespace CrestsEvolve.Features.Rage;

/// <summary>
/// 女巫普通亡怒（WIT-020~023）：一格面具自动进入；
/// 冲刺造成伤害、锯齿环可暴击、缚丝回血技能范围/伤害 ×1.5、下劈 ×1.5。
/// 伤害与范围倍率由 WitchRageDamagePatch / WitchRageDashPatch / WitchBindRangeScaler 消费，
/// 本行为只决定进入/退出。血上限为 1 的额外效果归亡怒plus（后续阶段）。
/// </summary>
public sealed class WitchRageBehavior : IRageBehavior
{
    private readonly Func<bool> _gateActive;

    public WitchRageBehavior(Func<bool>? gateActive = null) =>
        _gateActive = gateActive ?? (() => true);

    public string CrestId => "witch";

    public bool CanEnterRage(RageContext context) =>
        RageRules.IsOneMask(context) && _gateActive();

    public bool CanEnterSuperRage(RageContext context) =>
        _gateActive() && RageRules.CanAutoSuperRage(context); // WIT-024：通用自动规则
    public bool CanManualSuperRage(RageContext context) =>
        _gateActive() && RageRules.IsOneMask(context) && !context.HasFracturedMask; // WIT-024：未装备碎面甲
    public bool ShouldExit(RageContext context) =>
        !RageRules.IsOneMask(context) || !_gateActive();

    public bool ShouldResetOn(ResetReason reason) => true;

    public double SuperRageDurationSeconds => 10.0;
    public int AttacksPerBonus => 6;

    public RageHealDecision HandleHealRequest(RageContext context, RageHealRequest heal) =>
        RageHealDecision.Allow; // 2026-08-12 用户确认移除 2:1 蓝血转换，超级亡怒治疗恢复正常流程

    public RageDamageResponse OnPlayerDamaged(RageContext context, RageDamageEvent damage) =>
        RageDamageResponse.Keep;

    public void OnEnterRage(RageContext context) { }
    public void OnEnterSuperRage(RageContext context) { }
    public void OnExit(RageMode previous, RageContext context) { }
    public void Tick(double deltaSeconds, RageContext context) { }
}
