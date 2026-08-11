using System;
using System.Collections.Generic;
using GlobalEnums;
using GlobalSettings;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// WIT-020：女巫普通亡怒期间冲刺造成伤害（默认等于当前平A伤害 × 配置倍率）。
/// 挂在 HeroController.Dash Postfix（E1：私有方法，每帧调用）；用 cState.dashing 边沿检测
/// “本次冲刺只命中每个敌人一次”，冲刺结束/退出亡怒时复位。
/// 实现为短命扫掠 + 公开 HealthManager.Hit 直伤（替代运行时组装 DamageEnemies 的脆弱方案，U 待本机验证）。
/// </summary>
public static class WitchRageDashPatch
{
    /// <summary>冲刺伤害扫掠半径（U 启发式，待实测；约为近战判定长度）。</summary>
    public const float DashSweepRadius = 1.2f;

    private static readonly HashSet<HealthManager> HitThisDash = new();
    private static bool _dashInProgress;

    public static void Postfix(HeroController __instance)
    {
        if (!WitchRageBridge.IsActive())
        {
            Reset();
            return;
        }

        if (__instance == null)
        {
            Reset();
            return;
        }

        var dashing = __instance.cState != null && __instance.cState.dashing;
        if (!dashing)
        {
            Reset();
            return;
        }

        if (!_dashInProgress)
        {
            _dashInProgress = true;
            HitThisDash.Clear();
        }

        Sweep(__instance);
    }

    private static void Sweep(HeroController hero)
    {
        var nailDamage = PlayerData.instance != null ? PlayerData.instance.nailDamage : 0;
        var damage = (int)Math.Round(nailDamage * WitchRageBridge.DashDamageMultiplier());
        if (damage <= 0) return;

        var position = hero.transform.position;
        var colliders = Physics2D.OverlapCircleAll(new Vector2(position.x, position.y), DashSweepRadius);
        foreach (var collider in colliders)
        {
            if (collider == null) continue;
            var health = collider.GetComponentInParent<HealthManager>();
            if (health == null || health.gameObject == hero.gameObject) continue;
            if (!HitThisDash.Add(health)) continue;

            var hit = new HitInstance
            {
                Source = hero.gameObject,
                AttackType = AttackTypes.Nail,
                DamageDealt = damage,
                IsHeroDamage = true,
                IsFirstHit = true,
                DamageScalingLevel = 1,
                MagnitudeMultiplier = 1f,
                Multiplier = 1f,
            };
            health.Hit(hit);

            // WIT-024（亡怒plus）：冲刺命中恢复丝线。
            var silk = WitchRageBridge.DashSilkPerHit();
            if (silk > 0)
            {
                hero.AddSilk(silk, false, SilkSpool.SilkAddSource.Normal);
            }
        }
    }

    private static void Reset()
    {
        if (!_dashInProgress) return;
        _dashInProgress = false;
        HitThisDash.Clear();
    }
}
