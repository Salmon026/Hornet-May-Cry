using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using System;

namespace CrestsEvolve.Features.Rage;

/// <summary>
/// 猎手亡怒策略（HUN-020~025）：
/// 一格面具自动进入；超级亡怒自动进入要求“血量上限为一格 + 无碎面甲 + 无蓝血”；
/// 手动上+治疗在血量为 1 时把血量上限投影为 1 后进入；超级亡怒治疗键刷新 10 秒；
/// 受击不清空已叠加成，只有超级亡怒时间归 0 才清空（HUN-024）。
/// </summary>
public sealed class HunterRageBehavior : IRageBehavior
{
    private readonly HunterBalanceOptions _balance;
    private readonly Func<bool> _gateActive;

    public HunterRageBehavior(HunterBalanceOptions balance, Func<bool>? gateActive = null)
    {
        _balance = balance ?? throw new System.ArgumentNullException(nameof(balance));
        _gateActive = gateActive ?? (() => true);
    }

    public string CrestId => "hunter";

    public bool CanEnterRage(RageContext context) => RageRules.IsOneMask(context) && _gateActive();

    public bool CanEnterSuperRage(RageContext context) =>
        _gateActive() && RageRules.CanAutoSuperRage(context);

    public bool CanManualSuperRage(RageContext context) => true;

    public bool ShouldExit(RageContext context) => !RageRules.IsOneMask(context) || !_gateActive();

    public bool ShouldResetOn(ResetReason reason) => true;

    public double SuperRageDurationSeconds => _balance.SuperRageDurationSeconds;

    public int AttacksPerBonus => _balance.SuperRageHitsPerBonus;

    public RageHealDecision HandleHealRequest(RageContext context, RageHealRequest heal) =>
        RageHealDecision.RefreshSuperRage; // HUN-025

    public RageDamageResponse OnPlayerDamaged(RageContext context, RageDamageEvent damage) =>
        RageDamageResponse.Keep; // HUN-024：受击不清空，时间归 0 才清空

    public void OnEnterRage(RageContext context) { }
    public void OnEnterSuperRage(RageContext context) { }
    public void OnExit(RageMode previous, RageContext context) { }
    public void Tick(double deltaSeconds, RageContext context) { }
}
