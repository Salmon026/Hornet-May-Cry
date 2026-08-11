using System;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;

namespace CrestsEvolve.Features.Rage;

/// <summary>
/// 收割者亡怒（REA-020）与亡怒plus（REA-022/024/025）：一格面具自动进入亡怒并始终处于原版强化状态；
/// 超级亡怒按通用规则（1血 + 上限1格 + 无碎面甲 + 无蓝血）进入，暴击燃爆/首刀必暴/缚丝充能必暴
/// 由 ReaperSuperRagePatch / ReaperSuperRageBindCritPatch 消费；治疗键不特殊处理（放行）。
/// </summary>
public sealed class ReaperRageBehavior : IRageBehavior
{
    private readonly Func<bool> _gateActive;

    public ReaperRageBehavior(Func<bool>? gateActive = null) =>
        _gateActive = gateActive ?? (() => true);

    public string CrestId => "reaper";

    public bool CanEnterRage(RageContext context) =>
        RageRules.IsOneMask(context) && _gateActive();

    public bool CanEnterSuperRage(RageContext context) =>
        _gateActive() && RageRules.CanAutoSuperRage(context);
    public bool CanManualSuperRage(RageContext context) => true;

    public bool ShouldExit(RageContext context) =>
        !RageRules.IsOneMask(context) || !_gateActive();

    public bool ShouldResetOn(ResetReason reason) => true;

    public double SuperRageDurationSeconds => 10.0;
    public int AttacksPerBonus => 6;

    public RageHealDecision HandleHealRequest(RageContext context, RageHealRequest heal) =>
        RageHealDecision.Allow;

    public RageDamageResponse OnPlayerDamaged(RageContext context, RageDamageEvent damage) =>
        RageDamageResponse.Keep;

    public void OnEnterRage(RageContext context) { }
    public void OnEnterSuperRage(RageContext context) { }
    public void OnExit(RageMode previous, RageContext context) { }
    public void Tick(double deltaSeconds, RageContext context) { }
}
