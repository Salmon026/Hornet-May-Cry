using System;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;

namespace CrestsEvolve.Features.Rage;

/// <summary>
/// 萨满普通亡怒（SHA-020/021）：一格面具自动进入；
/// 剑气命中像平A一样回复丝线（平A范围内自然叠加），剑气/蓄力斩可暴击（10%）。
/// 回丝与暴击由 ShamanRageDamagePatch 消费，本行为只决定进入/退出。
/// </summary>
public sealed class ShamanRageBehavior : IRageBehavior
{
    private readonly Func<bool> _gateActive;

    public ShamanRageBehavior(Func<bool>? gateActive = null) =>
        _gateActive = gateActive ?? (() => true);

    public string CrestId => "spell";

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
