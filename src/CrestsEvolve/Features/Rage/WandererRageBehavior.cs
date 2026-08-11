using System;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;

namespace CrestsEvolve.Features.Rage;

/// <summary>
/// 漫步者亡怒（WAN-020）与亡怒plus（WAN-021/022）：一格面具自动进入；亡怒期间针刺/近战伤害 ×1.75；
/// 超级亡怒按通用规则进入，每 6 次命中 +2% 暴击率（WandererSuperRageCritPatch 消费），
/// 治疗键恢复 10 秒持续时间（xlsx 口径，WAN-022），受击不清空、时间归 0 才恢复原暴击率。
/// </summary>
public sealed class WandererRageBehavior : IRageBehavior
{
    private readonly Func<bool> _gateActive;

    public WandererRageBehavior(Func<bool>? gateActive = null) =>
        _gateActive = gateActive ?? (() => true);

    public string CrestId => "wanderer";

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
        RageHealDecision.RefreshSuperRage; // WAN-022（xlsx）：治疗键恢复 10 秒

    public RageDamageResponse OnPlayerDamaged(RageContext context, RageDamageEvent damage) =>
        RageDamageResponse.Keep;

    public void OnEnterRage(RageContext context) { }
    public void OnEnterSuperRage(RageContext context) { }
    public void OnExit(RageMode previous, RageContext context) { }
    public void Tick(double deltaSeconds, RageContext context) { }
}
